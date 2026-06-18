const express = require('express');
const router = express.Router();
const enquiries = [];

router.post('/', (req, res) => {
  const { name, email, phone, message, interest } = req.body;
  if (!name || !phone) return res.status(400).json({ success: false, message: 'Name and phone required.' });
  const entry = { id: Date.now(), name, email, phone, message, interest, createdAt: new Date().toISOString() };
  enquiries.push(entry);
  console.log('New enquiry:', entry);
  res.json({ success: true, message: 'Enquiry received. We will contact you shortly.', data: entry });
});

router.get('/', (req, res) => {
  res.json({ success: true, count: enquiries.length, data: enquiries });
});

module.exports = router;
