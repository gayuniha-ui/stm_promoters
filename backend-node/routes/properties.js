const express = require('express');
const router = express.Router();

let properties = [
  { id: 1, title: "5.5 Cents for sale near Prozone Mall", location: "Prozone Mall, Saravanampatty", price: "Rs.15 Lakhs/Cent (Negotiable)", size: "5.50", type: "Sell", dtcp: true },
  { id: 2, title: "5.5 Cents near Keeranatham IT Park", location: "Keeranatham IT Park", price: "Rs.17 Lakhs per cent", size: "5.50", type: "Sell", dtcp: false },
  { id: 3, title: "DTCP Approved Plots in Keeranatham Layout", location: "Keeranatham Layout", price: "Rs.12.90 Lakhs per cent", size: "1.00", type: "Sell", dtcp: true },
  { id: 4, title: "3.25 Cents near Aditya College. DTCP Approved.", location: "Aditya College, Sathy Road", price: "Rs.15 Lakhs per cent", size: "3.25", type: "Sell", dtcp: true },
  { id: 5, title: "5.5 Cents near Chitra Nagar", location: "Chitra Nagar, Amman Kovil", price: "Rs.22 Lakhs per cent", size: "5.50", type: "Sell", dtcp: false },
  { id: 6, title: "Residential Plot at Ganapathy", location: "Ganapathy, Coimbatore", price: "Rs.18 Lakhs per cent", size: "3.00", type: "Sell", dtcp: true }
];

router.get('/', (req, res) => {
  let result = [...properties];
  if (req.query.type) result = result.filter(p => p.type.toLowerCase() === req.query.type.toLowerCase());
  if (req.query.location) result = result.filter(p => p.location.toLowerCase().includes(req.query.location.toLowerCase()));
  res.json({ success: true, count: result.length, data: result });
});

router.get('/:id', (req, res) => {
  const prop = properties.find(p => p.id === parseInt(req.params.id));
  if (!prop) return res.status(404).json({ success: false, message: 'Property not found' });
  res.json({ success: true, data: prop });
});

router.post('/', (req, res) => {
  const { name, phone, title, location, area, price, type } = req.body;
  if (!title || !location || !phone) return res.status(400).json({ success: false, message: 'Title, location and phone required.' });
  const newProp = { id: Date.now(), title, location, price, size: area, type: type || 'Sell', contactName: name, contactPhone: phone, status: 'pending', createdAt: new Date().toISOString() };
  properties.push(newProp);
  res.status(201).json({ success: true, message: 'Property submitted for review.', data: newProp });
});

module.exports = router;
