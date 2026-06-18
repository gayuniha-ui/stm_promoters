const express = require('express');
const router  = express.Router();
const https   = require('https');

const SYSTEM_PROMPT = `You are the STM Promoters AI Assistant — a friendly, knowledgeable real estate chatbot for STM Promoters, a trusted property company in Coimbatore, Tamil Nadu, India.

COMPANY INFORMATION:
- Name: STM Promoters
- Location: Elango Street, Saravanampatti, Coimbatore, Tamil Nadu-641035
- Phone: +91 9442868876 | Email: stmpromoters@gmail.com
- Working Hours: Mon–Sat, 9 AM–6 PM | Experience: 30+ years

AVAILABLE PROPERTIES:
• 5.5 Cents near Prozone Mall, Saravanampatty | ₹15 Lakhs/Cent | DTCP: No
• 5.5 Cents near Keeranatham IT Park | ₹17 Lakhs/cent | DTCP: No
• DTCP Approved Plots in Keeranatham Layout | ₹12.90 Lakhs/cent | DTCP: Yes
• 3.25 Cents near Aditya College, Sathy Road | ₹15 Lakhs/cent | DTCP: Yes
• 5.5 Cents near Chitra Nagar, Amman Kovil | ₹22 Lakhs/cent | DTCP: No
• Residential Plot at Ganapathy | ₹18 Lakhs/cent | DTCP: Yes

SERVICES: Buy / Sell / Rent land, plots, homes. Free property listing available.

BEHAVIOR: Be warm, concise (2-3 paragraphs max), mention relevant properties with prices, always offer to connect via phone. Use Indian number formatting.`;

router.post('/', async (req, res) => {
  const { message, history = [] } = req.body;
  if (!message) return res.status(400).json({ error: 'Message required' });

  const apiKey = process.env.ANTHROPIC_API_KEY;
  if (!apiKey) {
    return res.status(503).json({ error: 'API key not configured. Add ANTHROPIC_API_KEY to .env' });
  }

  const messages = [
    ...history.slice(-8).filter(h => h.role && h.content),
    { role: 'user', content: message }
  ];

  const payload = JSON.stringify({
    model: 'claude-sonnet-4-20250514',
    max_tokens: 600,
    system: SYSTEM_PROMPT,
    messages
  });

  const options = {
    hostname: 'api.anthropic.com',
    path: '/v1/messages',
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'x-api-key': apiKey,
      'anthropic-version': '2023-06-01',
      'Content-Length': Buffer.byteLength(payload)
    }
  };

  const request = https.request(options, (response) => {
    let data = '';
    response.on('data', chunk => data += chunk);
    response.on('end', () => {
      try {
        const parsed = JSON.parse(data);
        if (parsed.content && parsed.content[0]) {
          res.json({ reply: parsed.content[0].text });
        } else {
          res.status(500).json({ error: 'Unexpected API response', detail: parsed });
        }
      } catch (e) {
        res.status(500).json({ error: 'Failed to parse AI response' });
      }
    });
  });

  request.on('error', (e) => res.status(500).json({ error: 'AI request failed', detail: e.message }));
  request.write(payload);
  request.end();
});

module.exports = router;
