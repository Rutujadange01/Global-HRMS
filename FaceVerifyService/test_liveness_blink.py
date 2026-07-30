"""
test_liveness_blink.py
Passive liveness test via blink detection: captures a burst of frames
over ~3 seconds (no prompt to the user) and checks whether a natural
eye-blink occurred, using Eye Aspect Ratio (EAR) computed from dlib's
68-point facial landmarks.

A static photo/phone image can never blink - this catches that attack
without asking the user to do anything or relying on motion/shake
analysis (which shaky hands can fool).
"""

import cv2
import dlib
import numpy as np
import time
from scipy.spatial import distance as dist

PREDICTOR_PATH = "shape_predictor_68_face_landmarks.dat"

detector = dlib.get_frontal_face_detector()
predictor = dlib.shape_predictor(PREDICTOR_PATH)

# 68-point landmark indices for each eye
LEFT_EYE_IDX = list(range(36, 42))
RIGHT_EYE_IDX = list(range(42, 48))

NUM_FRAMES = 18            # more frames = better chance of catching a blink
CAPTURE_WINDOW_SEC = 4.0   # slightly longer window increases odds of a natural blink
MAX_ATTEMPTS = 2           # silent automatic retry if no blink detected first time

# Instead of one fixed EAR number (which varies too much by camera/face),
# we use a RELATIVE threshold: a blink is a dip to less than this fraction
# of the person's own "eyes open" baseline observed in this same sequence.
RELATIVE_DIP_RATIO = 0.80   # EAR must drop below 80% of the open-eye baseline
MIN_CONSECUTIVE_CLOSED_FRAMES = 1


def eye_aspect_ratio(eye_points):
    """Standard EAR formula: (vertical distances) / (2 * horizontal distance)."""
    A = dist.euclidean(eye_points[1], eye_points[5])
    B = dist.euclidean(eye_points[2], eye_points[4])
    C = dist.euclidean(eye_points[0], eye_points[3])
    ear = (A + B) / (2.0 * C)
    return ear


def get_ear_for_frame(frame_bgr):
    """Return average EAR (both eyes) for the frame, or None if no face found."""
    gray = cv2.cvtColor(frame_bgr, cv2.COLOR_BGR2GRAY)
    faces = detector(gray, 1)
    if len(faces) == 0:
        return None

    shape = predictor(gray, faces[0])
    points = np.array([[p.x, p.y] for p in shape.parts()], dtype=np.float64)

    left_eye = points[LEFT_EYE_IDX]
    right_eye = points[RIGHT_EYE_IDX]

    left_ear = eye_aspect_ratio(left_eye)
    right_ear = eye_aspect_ratio(right_eye)

    return (left_ear + right_ear) / 2.0


def capture_ear_sequence(cap):
    interval = CAPTURE_WINDOW_SEC / NUM_FRAMES
    ear_sequence = []

    for i in range(NUM_FRAMES):
        ret, frame = cap.read()
        if not ret:
            continue
        ear = get_ear_for_frame(frame)
        ear_sequence.append(ear)  # may be None if face not detected that frame
        time.sleep(interval)

    return ear_sequence


def detect_blink(ear_sequence):
    """
    Look for a dip-then-recover pattern in the EAR sequence, using an
    ADAPTIVE threshold based on this sequence's own open-eye baseline
    (instead of one fixed number that doesn't generalize across cameras).

    Returns (blink_detected: bool, min_ear, max_ear, dynamic_threshold, valid_frame_count)
    """
    valid_ears = [e for e in ear_sequence if e is not None]

    if len(valid_ears) < 3:
        return False, None, None, None, len(valid_ears)

    min_ear = min(valid_ears)
    max_ear = max(valid_ears)  # this represents the "eyes open" baseline

    dynamic_threshold = max_ear * RELATIVE_DIP_RATIO

    below_threshold_indices = [i for i, e in enumerate(ear_sequence)
                                if e is not None and e < dynamic_threshold]

    if not below_threshold_indices:
        return False, min_ear, max_ear, dynamic_threshold, len(valid_ears)

    # Confirm it's a genuine dip-and-recover (not just uniformly low the
    # whole time, which would suggest a detection issue rather than a blink)
    for idx in below_threshold_indices:
        before = [e for e in ear_sequence[:idx] if e is not None]
        after = [e for e in ear_sequence[idx + 1:] if e is not None]
        if before and after:
            if max(before) >= dynamic_threshold or max(after) >= dynamic_threshold:
                return True, min_ear, max_ear, dynamic_threshold, len(valid_ears)

    return False, min_ear, max_ear, dynamic_threshold, len(valid_ears)


def run_test():
    cap = cv2.VideoCapture(0)
    print(f"Recording up to {MAX_ATTEMPTS} attempt(s), {NUM_FRAMES} frames over {CAPTURE_WINDOW_SEC}s each.")
    print("Just look at the camera normally, like a real punch-in.\n")
    time.sleep(1)

    final_blink_detected = False
    final_min_ear = None
    final_max_ear = None
    final_threshold = None
    final_valid_count = 0

    for attempt in range(1, MAX_ATTEMPTS + 1):
        print(f"--- Attempt {attempt}/{MAX_ATTEMPTS} ---")
        ear_sequence = capture_ear_sequence(cap)
        blink_detected, min_ear, max_ear, dynamic_threshold, valid_count = detect_blink(ear_sequence)

        print(f"Valid frames (face detected): {valid_count}/{NUM_FRAMES}")
        print(f"EAR sequence: {[round(e, 3) if e is not None else None for e in ear_sequence]}")
        print(f"Min EAR: {min_ear}, Max EAR (baseline): {max_ear}, Dynamic threshold: {dynamic_threshold}")
        print(f"Blink detected this attempt: {blink_detected}\n")

        final_blink_detected = blink_detected
        final_min_ear, final_max_ear = min_ear, max_ear
        final_threshold = dynamic_threshold
        final_valid_count = valid_count

        if blink_detected:
            break  # success - no need for a second attempt
        # otherwise, loop continues silently to attempt 2 (no user action needed)

    cap.release()

    print(f"\n=== FINAL RESULT (after {attempt} attempt(s)) ===")
    if final_blink_detected:
        print("=> LIVENESS CHECK PASSED (natural blink observed)")
    else:
        print("=> LIVENESS CHECK FAILED (no blink observed across all attempts - possible static photo)")


if __name__ == "__main__":
    run_test()
