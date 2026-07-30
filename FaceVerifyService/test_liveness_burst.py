"""
test_liveness_burst.py
Passive liveness test: captures a burst of frames over ~3 seconds
(simulating your existing countdown window) WITHOUT asking the user to
do anything special, then analyzes natural micro-movement to classify
real 3D face vs flat photo/screen.

Run this locally (inside your venv) to validate before wiring into
face_service.py.
"""

import cv2
import dlib
import numpy as np
import time

PREDICTOR_PATH = "shape_predictor_68_face_landmarks.dat"

detector = dlib.get_frontal_face_detector()
predictor = dlib.shape_predictor(PREDICTOR_PATH)

NUM_FRAMES = 10          # how many frames to capture
CAPTURE_WINDOW_SEC = 3.0  # spread across this many seconds (matches your countdown)


def get_landmarks(frame_bgr):
    gray = cv2.cvtColor(frame_bgr, cv2.COLOR_BGR2GRAY)
    faces = detector(gray, 1)
    if len(faces) == 0:
        return None
    shape = predictor(gray, faces[0])
    return np.array([[p.x, p.y] for p in shape.parts()], dtype=np.float64)


def capture_burst(cap):
    """Capture NUM_FRAMES landmark sets spread over CAPTURE_WINDOW_SEC."""
    interval = CAPTURE_WINDOW_SEC / NUM_FRAMES
    landmark_sequence = []

    for i in range(NUM_FRAMES):
        ret, frame = cap.read()
        if not ret:
            continue
        pts = get_landmarks(frame)
        if pts is not None:
            landmark_sequence.append(pts)
        time.sleep(interval)

    return landmark_sequence


def analyze_sequence(landmark_sequence):
    """
    Analyze the FULL sequence of landmark positions.

    1. Compute total motion energy (how much did points move overall?)
    2. Compute "flatness residual" — how well a single affine transform
       (rigid plane movement) explains motion from first frame to last frame.

    Returns (motion_energy, flatness_residual, verdict)
    """
    if len(landmark_sequence) < 3:
        return None, None, "INSUFFICIENT_FRAMES (face not detected reliably)"

    first = landmark_sequence[0]
    last = landmark_sequence[-1]

    face_width = np.linalg.norm(first[16] - first[0])  # normalize by face size

    # --- Motion energy: total movement across the whole sequence ---
    total_motion = 0.0
    for i in range(1, len(landmark_sequence)):
        diff = landmark_sequence[i] - landmark_sequence[i - 1]
        total_motion += np.linalg.norm(diff, axis=1).mean()
    motion_energy = (total_motion / face_width) if face_width > 0 else 0

    # --- Flatness residual: same affine-fit test as before, first vs last ---
    ones = np.ones((first.shape[0], 1))
    A = np.hstack([first, ones])
    M, _, _, _ = np.linalg.lstsq(A, last, rcond=None)
    predicted = A @ M
    residuals = np.linalg.norm(last - predicted, axis=1)
    flatness_residual = residuals.mean() / face_width

    # --- Verdict logic ---
    TOO_STILL_THRESHOLD = 0.003   # below this = suspiciously no natural motion at all
    FLATNESS_THRESHOLD = 0.015    # below this = motion looks like a flat plane moving

    if motion_energy < TOO_STILL_THRESHOLD:
        verdict = "SUSPICIOUS - too still (real people rarely hold this rigid)"
    elif flatness_residual < FLATNESS_THRESHOLD:
        verdict = "SUSPICIOUS - motion pattern looks flat (possible photo/screen)"
    else:
        verdict = "LIKELY REAL 3D FACE"

    return motion_energy, flatness_residual, verdict


def run_test():
    cap = cv2.VideoCapture(0)
    print(f"Recording {NUM_FRAMES} frames over {CAPTURE_WINDOW_SEC} seconds.")
    print("Just look at the camera normally, like a real punch-in — don't do anything special.\n")
    time.sleep(1)

    sequence = capture_burst(cap)
    cap.release()

    motion_energy, flatness_residual, verdict = analyze_sequence(sequence)

    print(f"\nFrames with detected face: {len(sequence)}/{NUM_FRAMES}")
    print(f"Motion energy:      {motion_energy}")
    print(f"Flatness residual:  {flatness_residual}")
    print(f"Verdict: {verdict}")


if __name__ == "__main__":
    run_test()
