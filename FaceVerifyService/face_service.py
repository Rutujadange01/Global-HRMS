from flask import Flask, request, jsonify
import face_recognition
import numpy as np
import base64
import io
import os
import cv2
import dlib
import logging
from datetime import datetime
from PIL import Image
from functools import wraps
from scipy.spatial import distance as dist

app = Flask(__name__)
API_KEY = os.environ.get('FACE_SERVICE_API_KEY', 'change-this-to-a-long-random-string')

# ============================================================
# DIAGNOSTIC LOGGING - writes EAR sequence/threshold/result for
# every liveness check to a local file, so real failures (e.g.
# morning punch-in asking for a hard blink) can be compared
# against successful ones (e.g. evening punch-out) using actual
# numbers instead of guessing.
# ============================================================
LOG_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "liveness_debug.log")
file_logger = logging.getLogger("liveness_debug")
file_logger.setLevel(logging.INFO)
_handler = logging.FileHandler(LOG_PATH)
_handler.setFormatter(logging.Formatter("%(asctime)s %(message)s"))
file_logger.addHandler(_handler)


def require_api_key(f):
    @wraps(f)
    def decorated(*args, **kwargs):
        provided_key = request.headers.get('X-API-Key')
        if provided_key != API_KEY:
            return jsonify({'isMatch': False, 'message': 'Unauthorized'}), 401
        return f(*args, **kwargs)
    return decorated


def base64_to_image_array(b64_string):
    img_bytes = base64.b64decode(b64_string)
    img = Image.open(io.BytesIO(img_bytes)).convert('RGB')
    return np.array(img)


def base64_to_bgr_frame(b64_string):
    """Same as base64_to_image_array but returns BGR (OpenCV format) for dlib/EAR."""
    rgb_array = base64_to_image_array(b64_string)
    return cv2.cvtColor(rgb_array, cv2.COLOR_RGB2BGR)


# ============================================================
# LIVENESS (BLINK) DETECTION - reused as-is from test_liveness_blink.py
# ============================================================
PREDICTOR_PATH = "shape_predictor_68_face_landmarks.dat"

detector = dlib.get_frontal_face_detector()
predictor = dlib.shape_predictor(PREDICTOR_PATH)

LEFT_EYE_IDX = list(range(36, 42))
RIGHT_EYE_IDX = list(range(42, 48))

RELATIVE_DIP_RATIO = 0.75  # blink = EAR dips below 75% of this sequence's open-eye baseline
ABSOLUTE_EAR_FLOOR = 0.21  # blink must ALSO cross this realistic eyes-closing EAR value
                             # (was 0.80 - that required a ~20% dip, which only a hard/
                             # deliberate blink reaches; a natural relaxed blink is often
                             # a smaller dip, so this is more sensitive to real blinks)

# Speed/accuracy balance: too aggressive a downscale + upsample=0 caused missed
# face detections on the frames right around the blink itself, which broke the
# before/after recovery check below and made a single genuine blink get missed
# (showing up as "needs multiple blink attempts"). 640px + upsample=1 restores
# reliable single-blink detection while still being faster than full-resolution
# frames with no resize at all.
DETECTION_MAX_WIDTH = 640
DETECTOR_UPSAMPLE = 1


def eye_aspect_ratio(eye_points):
    A = dist.euclidean(eye_points[1], eye_points[5])
    B = dist.euclidean(eye_points[2], eye_points[4])
    C = dist.euclidean(eye_points[0], eye_points[3])
    return (A + B) / (2.0 * C)


def get_ear_for_frame(frame_bgr):
    """Return average EAR (both eyes) for the frame, or None if no face found."""
    h, w = frame_bgr.shape[:2]
    if w > DETECTION_MAX_WIDTH:
        scale = DETECTION_MAX_WIDTH / float(w)
        frame_bgr = cv2.resize(frame_bgr, (DETECTION_MAX_WIDTH, int(h * scale)), interpolation=cv2.INTER_AREA)

    gray = cv2.cvtColor(frame_bgr, cv2.COLOR_BGR2GRAY)
    faces = detector(gray, DETECTOR_UPSAMPLE)
    if len(faces) == 0:
        return None

    shape = predictor(gray, faces[0])
    points = np.array([[p.x, p.y] for p in shape.parts()], dtype=np.float64)

    left_eye = points[LEFT_EYE_IDX]
    right_eye = points[RIGHT_EYE_IDX]

    left_ear = eye_aspect_ratio(left_eye)
    right_ear = eye_aspect_ratio(right_eye)

    return (left_ear + right_ear) / 2.0


def detect_blink(ear_sequence):
    """
    Same adaptive dip-then-recover logic as test_liveness_blink.py.
    Returns (blink_detected, min_ear, max_ear, dynamic_threshold, valid_frame_count)
    """
    valid_ears = [e for e in ear_sequence if e is not None]

    if len(valid_ears) < 3:
        return False, None, None, None, len(valid_ears)

    min_ear = min(valid_ears)
    max_ear = max(valid_ears)
    dynamic_threshold = max_ear * RELATIVE_DIP_RATIO
    below_threshold_indices = [i for i, e in enumerate(ear_sequence)
                                if e is not None and e < dynamic_threshold and e < ABSOLUTE_EAR_FLOOR]

    if not below_threshold_indices:
        return False, min_ear, max_ear, dynamic_threshold, len(valid_ears)

    for idx in below_threshold_indices:
        before = [e for e in ear_sequence[:idx] if e is not None]
        after = [e for e in ear_sequence[idx + 1:] if e is not None]

        # Ideal case: eyes-open frames confirmed on both sides of the dip.
        if before and after:
            if max(before) >= dynamic_threshold or max(after) >= dynamic_threshold:
                return True, min_ear, max_ear, dynamic_threshold, len(valid_ears)

        # Edge case: the dip landed right at the start or end of the capture
        # window (e.g. the person blinked just as recording began), so only
        # one side has valid frames. Still count it as a genuine blink if that
        # one side clearly recovers to the open-eye baseline.
        elif before and max(before) >= dynamic_threshold:
            return True, min_ear, max_ear, dynamic_threshold, len(valid_ears)
        elif after and max(after) >= dynamic_threshold:
            return True, min_ear, max_ear, dynamic_threshold, len(valid_ears)

    return False, min_ear, max_ear, dynamic_threshold, len(valid_ears)


# ============================================================
# EXISTING ROUTE - untouched
# ============================================================
@app.route('/verify-face', methods=['POST'])
@require_api_key
def verify_face():
    data = request.get_json()
    captured_b64 = data.get('capturedImageBase64')
    stored_b64 = data.get('storedImageBase64')
    threshold = data.get('threshold', 0.5)

    if not captured_b64 or not stored_b64:
        return jsonify({'isMatch': False, 'message': 'Both images are required'}), 400

    try:
        captured_img = base64_to_image_array(captured_b64)
        stored_img = base64_to_image_array(stored_b64)
    except Exception as e:
        return jsonify({'isMatch': False, 'message': f'Invalid image data: {str(e)}'}), 400

    captured_encodings = face_recognition.face_encodings(captured_img)
    if len(captured_encodings) == 0:
        return jsonify({'isMatch': False, 'message': 'No face detected in captured photo. Try better lighting or face the camera directly.'})

    stored_encodings = face_recognition.face_encodings(stored_img)
    if len(stored_encodings) == 0:
        return jsonify({'isMatch': False, 'message': 'No face detected in stored reference photo.'})

    captured_encoding = captured_encodings[0]
    stored_encoding = stored_encodings[0]

    distance = face_recognition.face_distance([stored_encoding], captured_encoding)[0]
    is_match = distance <= threshold

    return jsonify({
        'isMatch': bool(is_match),
        'distance': float(distance),
        'confidence': float(1 - distance),
        'message': 'Face verified' if is_match else 'Face does not match the stored record'
    })


# ============================================================
# NEW ROUTE - liveness (blink) check + face match, combined
# ============================================================
@app.route('/verify-liveness-and-face', methods=['POST'])
@require_api_key
def verify_liveness_and_face():
    data = request.get_json()
    frames_b64 = data.get('frames')
    stored_b64 = data.get('storedImageBase64')
    threshold = data.get('threshold', 0.5)

    if not frames_b64 or not isinstance(frames_b64, list) or len(frames_b64) == 0:
        return jsonify({'isMatch': False, 'message': 'No frames received for liveness check'}), 400

    # Frame count/window length is controlled by the frontend burst capture
    # (see autoCapture() in the punch page). Detection speed here is tuned
    # via DETECTION_MAX_WIDTH / DETECTOR_UPSAMPLE above.

    if not stored_b64:
        return jsonify({'isMatch': False, 'message': 'Stored reference image is required'}), 400

    # ---- STEP 1: Decode all frames to BGR for EAR/blink analysis ----
    bgr_frames = []
    for b64 in frames_b64:
        try:
            bgr_frames.append(base64_to_bgr_frame(b64))
        except Exception:
            bgr_frames.append(None)  # keep alignment; treated as no-face frame below

    ear_sequence = []
    for frame in bgr_frames:
        if frame is None:
            ear_sequence.append(None)
        else:
            ear_sequence.append(get_ear_for_frame(frame))

    blink_detected, min_ear, max_ear, dynamic_threshold, valid_count = detect_blink(ear_sequence)

    # Log the raw data for this attempt so we can diagnose lighting/time-of-day
    # differences later using real numbers (e.g. compare a failed morning
    # punch-in log entry against a passing evening punch-out one).
    try:
        file_logger.info(
            "LIVENESS_CHECK hour=%d frames=%d valid=%d min_ear=%s max_ear=%s "
            "threshold=%s blink=%s ear_sequence=%s",
            datetime.now().hour, len(frames_b64), valid_count,
            round(min_ear, 4) if min_ear is not None else None,
            round(max_ear, 4) if max_ear is not None else None,
            round(dynamic_threshold, 4) if dynamic_threshold is not None else None,
            blink_detected,
            [round(e, 3) if e is not None else None for e in ear_sequence]
        )
    except Exception:
        pass  # logging must never break the actual verification flow

    if not blink_detected:
        return jsonify({
            'isMatch': False,
            'message': 'Liveness check failed - no blink detected. Please look at the camera naturally and try again.',
            'distance': 0.0,
            'confidence': 0.0
        })

    # ---- STEP 2: Liveness passed - run face match using the LAST frame ----
    try:
        # Use the last frame that actually had a detected face for the best encoding chance
        last_good_index = None
        for i in range(len(ear_sequence) - 1, -1, -1):
            if ear_sequence[i] is not None:
                last_good_index = i
                break

        if last_good_index is None:
            return jsonify({'isMatch': False, 'message': 'No usable frame with a detected face for identity check.'})

        captured_img = base64_to_image_array(frames_b64[last_good_index])
        stored_img = base64_to_image_array(stored_b64)
    except Exception as e:
        return jsonify({'isMatch': False, 'message': f'Invalid image data: {str(e)}'}), 400

    captured_encodings = face_recognition.face_encodings(captured_img)
    if len(captured_encodings) == 0:
        return jsonify({'isMatch': False, 'message': 'No face detected clearly enough for identity verification. Try better lighting.'})

    stored_encodings = face_recognition.face_encodings(stored_img)
    if len(stored_encodings) == 0:
        return jsonify({'isMatch': False, 'message': 'No face detected in stored reference photo.'})

    captured_encoding = captured_encodings[0]
    stored_encoding = stored_encodings[0]

    distance = face_recognition.face_distance([stored_encoding], captured_encoding)[0]
    is_match = distance <= threshold

    return jsonify({
        'isMatch': bool(is_match),
        'distance': float(distance),
        'confidence': float(1 - distance),
        'message': 'Face verified (liveness + identity confirmed)' if is_match else 'Identity does not match the stored record'
    })


@app.route('/health', methods=['GET'])
def health():
    return jsonify({'status': 'ok'})


if __name__ == '__main__':
    app.run(host='127.0.0.1', port=5001, debug=False)
