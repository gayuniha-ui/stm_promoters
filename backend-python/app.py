from flask import Flask, request, jsonify
from flask_cors import CORS
import uuid
import datetime
import json
import os

app = Flask(__name__)
CORS(app)

# ─── Mock Database ────────────────────────────────────────────────────────────

PROPERTIES = [
    {
        "id": "1",
        "title": "5.5 Cents for sale near Prozone Mall",
        "location": "Prozone Mall, Saravanampatty",
        "price": "₹15 Lakhs/Cent",
        "negotiable": True,
        "size": "5.50 cents",
        "type": "Sell",
        "category": "Land",
        "image": "https://images.unsplash.com/photo-1500382017468-9049fed747ef?w=500&q=80",
        "description": "Prime land near Prozone Mall, excellent connectivity and rapid development zone.",
        "dtcp": True,
        "featured": True,
        "posted_date": "2024-12-01"
    },
    {
        "id": "2",
        "title": "5.5 Cents for sale near Keeranatham IT Park",
        "location": "Keeranatham IT Park",
        "price": "₹17 Lakhs per cent",
        "negotiable": False,
        "size": "5.50 cents",
        "type": "Sell",
        "category": "Land",
        "image": "https://images.unsplash.com/photo-1558618666-fcd25c85cd64?w=500&q=80",
        "description": "Strategic location near IT Park, ideal for residential or commercial development.",
        "dtcp": True,
        "featured": True,
        "posted_date": "2024-11-20"
    },
    {
        "id": "3",
        "title": "DTCP Approved Plots in Keeranatham Layout (1 to 5 Cents)",
        "location": "Keeranatham Layout",
        "price": "₹12.90 Lakhs per cent",
        "negotiable": True,
        "size": "1.00 - 5.00 cents",
        "type": "Sell",
        "category": "Plot",
        "image": "https://images.unsplash.com/photo-1512917774080-9991f1c4c750?w=500&q=80",
        "description": "DTCP approved plots available in various sizes. Gated layout with all amenities.",
        "dtcp": True,
        "featured": True,
        "posted_date": "2024-11-15"
    },
    {
        "id": "4",
        "title": "3.25 Cents near Aditya College. DTCP Approved.",
        "location": "Aditya College, Sathy Road",
        "price": "₹15 Lakhs per cent",
        "negotiable": True,
        "size": "3.25 cents",
        "type": "Sell",
        "category": "Land",
        "image": "https://images.unsplash.com/photo-1448630360428-65456885c650?w=500&q=80",
        "description": "Well-connected land parcel near educational hub on Sathy Road.",
        "dtcp": True,
        "featured": True,
        "posted_date": "2024-11-10"
    },
    {
        "id": "5",
        "title": "5.5 Cents near Chitra Nagar, 22 Lakhs per cent",
        "location": "Chitra Nagar, Amman Kovil",
        "price": "₹22 Lakhs per cent",
        "negotiable": True,
        "size": "5.50 cents",
        "type": "Sell",
        "category": "Land",
        "image": "https://images.unsplash.com/photo-1570129477492-45c003edd2be?w=500&q=80",
        "description": "Premium location in Chitra Nagar with excellent road access.",
        "dtcp": False,
        "featured": True,
        "posted_date": "2024-11-05"
    },
    {
        "id": "6",
        "title": "2 BHK House for Rent in Saravanampatti",
        "location": "Saravanampatti, Coimbatore",
        "price": "₹12,000/month",
        "negotiable": False,
        "size": "950 sq ft",
        "type": "Rent",
        "category": "House",
        "image": "https://images.unsplash.com/photo-1493809842364-78817add7ffb?w=500&q=80",
        "description": "Modern 2BHK with all amenities, car parking, and power backup.",
        "dtcp": False,
        "featured": False,
        "posted_date": "2024-10-25"
    },
    {
        "id": "7",
        "title": "Commercial Space for Rent near Gandhipuram",
        "location": "Gandhipuram, Coimbatore",
        "price": "₹35,000/month",
        "negotiable": True,
        "size": "1200 sq ft",
        "type": "Rent",
        "category": "Commercial",
        "image": "https://images.unsplash.com/photo-1497366216548-37526070297c?w=500&q=80",
        "description": "Prime commercial space on main road, suitable for offices or retail.",
        "dtcp": False,
        "featured": False,
        "posted_date": "2024-10-20"
    },
    {
        "id": "8",
        "title": "10 Cents Agricultural Land – Kinathukadavu",
        "location": "Kinathukadavu, Coimbatore",
        "price": "₹3 Lakhs per cent",
        "negotiable": True,
        "size": "10.00 cents",
        "type": "Sell",
        "category": "Agricultural",
        "image": "https://images.unsplash.com/photo-1464226184884-fa280b87c399?w=500&q=80",
        "description": "Fertile agricultural land with water facility and road access.",
        "dtcp": False,
        "featured": False,
        "posted_date": "2024-10-15"
    },
    {
        "id": "9",
        "title": "3 BHK Villa for Sale in Ganapathy",
        "location": "Ganapathy, Coimbatore",
        "price": "₹85 Lakhs",
        "negotiable": True,
        "size": "1800 sq ft",
        "type": "Sell",
        "category": "Villa",
        "image": "https://images.unsplash.com/photo-1600596542815-ffad4c1539a9?w=500&q=80",
        "description": "Luxurious 3BHK villa with modular kitchen, terrace garden, and 2-car garage.",
        "dtcp": True,
        "featured": False,
        "posted_date": "2024-10-10"
    }
]

ENQUIRIES = []
CONTACT_MESSAGES = []
ADS = []

# ─── Routes ───────────────────────────────────────────────────────────────────

@app.route('/health', methods=['GET'])
def health():
    return jsonify({"status": "ok", "service": "STM Promoters Python API", "version": "1.0.0"})

@app.route('/stats', methods=['GET'])
def stats():
    return jsonify({
        "experience": 30,
        "propertiesBought": len([p for p in PROPERTIES if p['type'] == 'Rent']) + 1284,
        "propertiesSold": len([p for p in PROPERTIES if p['type'] == 'Sell']) + 2354,
        "totalListings": len(PROPERTIES)
    })

@app.route('/properties', methods=['GET'])
def get_properties():
    prop_type = request.args.get('type', '')
    location = request.args.get('location', '').lower()
    category = request.args.get('category', '')
    page = int(request.args.get('page', 1))
    limit = int(request.args.get('limit', 9))

    filtered = PROPERTIES[:]

    if prop_type:
        filtered = [p for p in filtered if p['type'].lower() == prop_type.lower()]
    if location:
        filtered = [p for p in filtered if location in p['location'].lower()]
    if category:
        filtered = [p for p in filtered if p['category'].lower() == category.lower()]

    total = len(filtered)
    start = (page - 1) * limit
    end = start + limit
    paginated = filtered[start:end]

    return jsonify({
        "properties": paginated,
        "total": total,
        "page": page,
        "totalPages": (total + limit - 1) // limit,
        "limit": limit
    })

@app.route('/properties/<prop_id>', methods=['GET'])
def get_property(prop_id):
    prop = next((p for p in PROPERTIES if p['id'] == prop_id), None)
    if not prop:
        return jsonify({"error": "Property not found"}), 404
    similar = [p for p in PROPERTIES if p['category'] == prop['category'] and p['id'] != prop_id][:3]
    return jsonify({"property": prop, "similar": similar})

@app.route('/post-ad', methods=['POST'])
def post_ad():
    data = request.json
    required = ['name', 'phone', 'propertyType', 'location', 'price', 'description']
    missing = [f for f in required if not data.get(f)]
    if missing:
        return jsonify({"error": f"Missing fields: {', '.join(missing)}"}), 400

    ad = {
        "id": str(uuid.uuid4()),
        "name": data['name'],
        "phone": data['phone'],
        "email": data.get('email', ''),
        "propertyType": data['propertyType'],
        "adType": data.get('adType', 'Sell'),
        "location": data['location'],
        "size": data.get('size', ''),
        "price": data['price'],
        "description": data['description'],
        "dtcp": data.get('dtcp', False),
        "status": "pending",
        "submitted_at": datetime.datetime.now().isoformat()
    }
    ADS.append(ad)

    return jsonify({
        "success": True,
        "message": "Your ad has been submitted successfully! Our team will review and publish it shortly.",
        "adId": ad['id']
    })

@app.route('/contact', methods=['POST'])
def contact():
    data = request.json
    required = ['name', 'phone', 'message']
    missing = [f for f in required if not data.get(f)]
    if missing:
        return jsonify({"error": f"Missing fields: {', '.join(missing)}"}), 400

    msg = {
        "id": str(uuid.uuid4()),
        "name": data['name'],
        "phone": data['phone'],
        "email": data.get('email', ''),
        "subject": data.get('subject', 'General Inquiry'),
        "message": data['message'],
        "submitted_at": datetime.datetime.now().isoformat()
    }
    CONTACT_MESSAGES.append(msg)

    return jsonify({
        "success": True,
        "message": "Thank you for contacting STM Promoters! We will get back to you within 24 hours."
    })

@app.route('/enquiry', methods=['POST'])
def enquiry():
    data = request.json
    enq = {
        "id": str(uuid.uuid4()),
        "name": data.get('name', ''),
        "phone": data.get('phone', ''),
        "email": data.get('email', ''),
        "propertyId": data.get('propertyId', ''),
        "message": data.get('message', ''),
        "submitted_at": datetime.datetime.now().isoformat()
    }
    ENQUIRIES.append(enq)
    return jsonify({"success": True, "message": "Enquiry submitted successfully! We'll contact you soon."})

if __name__ == '__main__':
    port = int(os.environ.get('PORT', 5000))
    debug = os.environ.get('FLASK_DEBUG', 'true').lower() == 'true'
    print(f"🐍 STM Promoters Python API running on http://localhost:{port}")
    app.run(host='0.0.0.0', port=port, debug=debug)
