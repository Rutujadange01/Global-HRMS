// Face Detection using TensorFlow.js (Client-side)

let faceDetectionModel = null;
let isDetecting = false;
let faceCount = 0;

// Load face detection models from local models folder
async function loadFaceDetectionModels() {
    try {
        // Load models from your local files
        await faceapi.nets.tinyFaceDetector.loadFromUri('/models');
        await faceapi.nets.faceLandmark68Net.loadFromUri('/models');
        await faceapi.nets.faceRecognitionNet.loadFromUri('/models');

        console.log('Face detection models loaded');
        return true;
    } catch (error) {
        console.error('Error loading face detection models:', error);
        return false;
    }
}

// Start face detection on video stream
async function startFaceDetection(videoElement) {
    if (!faceDetectionModel) {
        const loaded = await loadFaceDetectionModels();
        if (!loaded) {
            console.log('Using fallback face detection');
            return false;
        }
    }

    isDetecting = true;

    const detectFaces = async () => {
        if (!isDetecting) return;

        try {
            const detections = await faceapi.detectAllFaces(
                videoElement,
                new faceapi.TinyFaceDetectorOptions()
            );

            faceCount = detections.length;
            updateFaceDetectionUI(detections);

            // Draw face boxes
            const canvas = document.getElementById('canvasElement');
            if (canvas) {
                canvas.width = videoElement.videoWidth;
                canvas.height = videoElement.videoHeight;

                const context = canvas.getContext('2d');
                context.clearRect(0, 0, canvas.width, canvas.height);

                detections.forEach(detection => {
                    context.strokeStyle = '#00ff00';
                    context.lineWidth = 2;
                    context.strokeRect(
                        detection.box.x,
                        detection.box.y,
                        detection.box.width,
                        detection.box.height
                    );
                });
            }
        } catch (error) {
            console.error('Face detection error:', error);
        }

        if (isDetecting) {
            requestAnimationFrame(detectFaces);
        }
    };

    detectFaces();
    return true;
}

function stopFaceDetection() {
    isDetecting = false;
    faceCount = 0;

    const canvas = document.getElementById('canvasElement');
    if (canvas) {
        const context = canvas.getContext('2d');
        context.clearRect(0, 0, canvas.width, canvas.height);
    }

    updateFaceDetectionUI([]);
}

function updateFaceDetectionUI(detections) {
    const faceCountElement = document.getElementById('faceCountDisplay');
    const confidenceElement = document.getElementById('confidenceDisplay');

    if (faceCountElement) {
        if (detections.length > 0) {
            faceCountElement.innerHTML = `
                <i class="bi bi-person me-2"></i>
                <span>${detections.length} face(s) detected</span>
            `;
            faceCountElement.className = 'badge bg-success';

            // Calculate average confidence
            const avgConfidence = detections.reduce((sum, det) => sum + det.score, 0) / detections.length;

            if (confidenceElement) {
                confidenceElement.innerHTML = `
                    <i class="bi bi-graph-up me-2"></i>
                    <span>Confidence: ${Math.round(avgConfidence * 100)}%</span>
                `;
            }
        } else {
            faceCountElement.innerHTML = `
                <i class="bi bi-person me-2"></i>
                <span>No faces detected</span>
            `;
            faceCountElement.className = 'badge bg-danger';

            if (confidenceElement) {
                confidenceElement.innerHTML = `
                    <i class="bi bi-graph-up me-2"></i>
                    <span>Confidence: 0%</span>
                `;
            }
        }
    }
}

// Client-side face matching (optional)
async function matchFaceClientSide(capturedImage, storedImage) {
    try {
        // Load both images
        const captured = await faceapi.fetchImage(capturedImage);
        const stored = await faceapi.fetchImage(storedImage);

        // Get face descriptors
        const capturedDescriptor = await faceapi.computeFaceDescriptor(captured);
        const storedDescriptor = await faceapi.computeFaceDescriptor(stored);

        // Calculate Euclidean distance
        const distance = faceapi.euclideanDistance(capturedDescriptor, storedDescriptor);

        // Convert to similarity score (0-1)
        const similarity = 1 - Math.min(distance, 1);

        return {
            match: similarity >= 0.6, // 60% threshold
            confidence: similarity,
            distance: distance
        };
    } catch (error) {
        console.error('Face matching error:', error);
        return {
            match: false,
            confidence: 0,
            error: error.message
        };
    }
}