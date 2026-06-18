#!/bin/bash
# STM Promoters — One-command startup script

echo "🏠 Starting STM Promoters Website..."
echo ""

# Start Python API
echo "🐍 Starting Python Flask API (port 5000)..."
cd backend-python
pip install -r requirements.txt -q
python app.py &
PYTHON_PID=$!
echo "   Python API started (PID: $PYTHON_PID)"

# Wait for Python to be ready
sleep 2

# Start Node.js
echo ""
echo "⚡ Starting Node.js Server (port 3000)..."
cd ../backend-node
npm install --silent
npm start &
NODE_PID=$!
echo "   Node.js started (PID: $NODE_PID)"

echo ""
echo "✅ STM Promoters is running!"
echo "   🌐 Open: http://localhost:3000"
echo ""
echo "   Press Ctrl+C to stop all servers"

# Cleanup on exit
trap "kill $PYTHON_PID $NODE_PID 2>/dev/null; echo 'Servers stopped.'" EXIT
wait
