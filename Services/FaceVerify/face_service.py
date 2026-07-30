from flask import Flask, request, jsonify
import face_recognition
import numpy as np
import base64
import io
import os
from PIL import Image
from functools import wraps

app = Flask(__name__)

API_KEY = os.environ.get('FACE_SERVICE_API_KEY', 'change-this-to-a-long-random-string')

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

@app.route('/health', methods=['GET'])
def health():
    return jsonify({'status': 'ok'})

if __name__ == '__main__':
    app.run(host='127.0.0.1', port=5001, debug=True)