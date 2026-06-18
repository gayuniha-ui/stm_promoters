require("dotenv").config();
const express = require('express');
const cors = require('cors');
const path = require('path');
const contactRoutes = require('./routes/contact');
const propertyRoutes = require('./routes/properties');
const chatRoutes = require('./routes/chat');

const app = express();
const PORT = process.env.PORT || 3000;

// Middleware
app.use(cors());
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

// Serve the original static frontend
app.use(express.static(path.join(__dirname, '../frontend')));

// Serve the new React frontend build if it exists
const reactBuildPath = path.join(__dirname, '../frontend/dist');
if (require('fs').existsSync(reactBuildPath)) {
  app.use(express.static(reactBuildPath));
}

// API Routes
app.use('/api/contact', contactRoutes);
app.use('/api/properties', propertyRoutes);
app.use('/api/chat', chatRoutes);

// Python API proxy (optional integration)
app.use('/py-api', async (req, res) => {
  try {
    const axios = require('axios');
    const response = await axios({
      method: req.method,
      url: `http://localhost:8000${req.url}`,
      data: req.body,
      headers: { 'Content-Type': 'application/json' }
    });
    res.json(response.data);
  } catch (err) {
    res.status(500).json({ error: 'Python API not available', detail: err.message });
  }
});

// Catch-all: serve frontend
app.get('*', (req, res) => {
  if (require('fs').existsSync(path.join(__dirname, '../frontend/dist/index.html'))) {
    res.sendFile(path.join(__dirname, '../frontend/dist/index.html'));
  } else {
    res.sendFile(path.join(__dirname, '../frontend/index.html'));
  }
});

app.listen(PORT, () => {
  console.log(`✅ STM Promoters server running at http://localhost:${PORT}`);
});
