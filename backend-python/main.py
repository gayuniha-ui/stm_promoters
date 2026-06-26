"""
STM Promoters - Python FastAPI Backend
Run: uvicorn main:app --reload --port 8000
"""
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
from typing import Optional, List
from datetime import datetime
from semantic_search import router as semantic_search_router

app = FastAPI(title="STM Promoters API", version="1.0.0", description="Real estate platform API")

app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

app.include_router(semantic_search_router)

# ===== MODELS =====
class ContactForm(BaseModel):
    name: str
    phone: str
    email: Optional[str] = None
    message: Optional[str] = None
    interest: Optional[str] = None

class PropertyCreate(BaseModel):
    name: str
    phone: str
    email: Optional[str] = None
    title: str
    location: str
    area: Optional[str] = None
    price: Optional[str] = None
    type: Optional[str] = "Sell"
    property_type: Optional[str] = None
    dtcp: Optional[str] = None
    description: Optional[str] = None

# ===== IN-MEMORY DATA =====
enquiries_db: List[dict] = []
properties_db: List[dict] = [
    {"id": 1, "title": "5.5 Cents near Prozone Mall", "location": "Prozone Mall, Saravanampatty", "price": "Rs.15 Lakhs/Cent", "size": "5.50", "type": "Sell", "dtcp": True},
    {"id": 2, "title": "5.5 Cents near Keeranatham IT Park", "location": "Keeranatham IT Park", "price": "Rs.17 Lakhs per cent", "size": "5.50", "type": "Sell", "dtcp": False},
    {"id": 3, "title": "DTCP Approved Plots in Keeranatham", "location": "Keeranatham Layout", "price": "Rs.12.90 Lakhs per cent", "size": "1.00", "type": "Sell", "dtcp": True},
    {"id": 4, "title": "3.25 Cents near Aditya College", "location": "Aditya College, Sathy Road", "price": "Rs.15 Lakhs per cent", "size": "3.25", "type": "Sell", "dtcp": True},
    {"id": 5, "title": "5.5 Cents near Chitra Nagar", "location": "Chitra Nagar, Amman Kovil", "price": "Rs.22 Lakhs per cent", "size": "5.50", "type": "Sell", "dtcp": False},
    {"id": 6, "title": "Residential Plot at Ganapathy", "location": "Ganapathy, Coimbatore", "price": "Rs.18 Lakhs per cent", "size": "3.00", "type": "Sell", "dtcp": True},
]

# ===== ROUTES =====
@app.get("/")
def root():
    return {"message": "STM Promoters API is running", "version": "1.0.0", "docs": "/docs"}

@app.get("/health")
def health():
    return {"status": "ok", "timestamp": datetime.now().isoformat()}

@app.get("/api/properties")
def get_properties(type: Optional[str] = None, location: Optional[str] = None):
    result = properties_db.copy()
    if type:
        result = [p for p in result if p["type"].lower() == type.lower()]
    if location:
        result = [p for p in result if location.lower() in p["location"].lower()]
    return {"success": True, "count": len(result), "data": result}

@app.get("/api/properties/{property_id}")
def get_property(property_id: int):
    prop = next((p for p in properties_db if p["id"] == property_id), None)
    if not prop:
        raise HTTPException(status_code=404, detail="Property not found")
    return {"success": True, "data": prop}

@app.post("/api/properties")
def create_property(data: PropertyCreate):
    new_prop = {
        "id": len(properties_db) + 1,
        "title": data.title,
        "location": data.location,
        "price": data.price,
        "size": data.area,
        "type": data.type or "Sell",
        "dtcp": data.dtcp == "Yes",
        "description": data.description,
        "contact_name": data.name,
        "contact_phone": data.phone,
        "status": "pending",
        "created_at": datetime.now().isoformat()
    }
    properties_db.append(new_prop)
    return {"success": True, "message": "Property submitted for review.", "data": new_prop}

@app.post("/api/contact")
def submit_contact(data: ContactForm):
    entry = {
        "id": len(enquiries_db) + 1,
        "name": data.name,
        "phone": data.phone,
        "email": data.email,
        "message": data.message,
        "interest": data.interest,
        "created_at": datetime.now().isoformat()
    }
    enquiries_db.append(entry)
    print(f"New enquiry: {entry}")
    return {"success": True, "message": "Enquiry received. We will contact you shortly.", "data": entry}

@app.get("/api/enquiries")
def get_enquiries():
    return {"success": True, "count": len(enquiries_db), "data": enquiries_db}
