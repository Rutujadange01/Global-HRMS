import requests
import base64

with open("test_stored.jpg", "rb") as f:
    stored_b64 = base64.b64encode(f.read()).decode()

response = requests.post(
    "http://127.0.0.1:5001/verify-face",
    json={
        "capturedImageBase64": stored_b64,
        "storedImageBase64": stored_b64,
        "threshold": 0.5
    },
    headers={"X-API-Key": "TECHNO@t2026"}
)
print(response.json())