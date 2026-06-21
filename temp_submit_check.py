import re, urllib.request, urllib.parse, http.cookiejar

base = 'http://localhost:5282'

cj = http.cookiejar.CookieJar()
opener = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(cj))

page = opener.open(base + '/Home/PostAd')
html = page.read().decode('utf-8')
match = re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"', html)
if not match:
    print('Token not found')
    print(html[html.find('__RequestVerificationToken')-200:html.find('__RequestVerificationToken')+500])
    raise SystemExit(1)

token = match.group(1)
print('token found:', token)

fields = {
    'Name': 'Test Owner',
    'Phone': '+91 9876543210',
    'Email': 'owner@example.com',
    'OwnerType': 'Owner',
    'AdType': 'Sell',
    'PropertyType': 'Residential',
    'Title': 'Test Property Listing',
    'Price': 'Rs. 10 Lakhs',
    'Location': 'Coimbatore',
    'Address': 'Main Road',
    'LandArea': '1000',
    'LandAreaUnit': 'sqft',
    'BuiltupArea': '800',
    'BuiltupAreaUnit': 'sqft',
    'Bedrooms': '2',
    'Bathrooms': '2',
    'Facing': 'East',
    'PropertyAge': 'New',
    'RoadWidth': '30 ft',
    'Availability': 'Ready to move',
    'Deposit': '1 lakh',
    'RentalPreference': 'Family',
    'WaterSource': 'Borewell',
    'CropSoil': 'Red soil',
    'SuitableFor': 'Office',
    'CommercialFacilities': 'Parking',
    'Approval': 'DTCP',
    'Utilities': 'Ready',
    'Amenities': 'Parking',
    'YoutubeUrl': 'https://www.youtube.com/watch?v=test',
    'InstagramUrl': 'https://www.instagram.com/p/test',
    'HomeTour': 'Yes',
    'HomeTourNotes': 'Available on weekends',
    'Description': 'This is a test property submission for verification.',
    'Consent': 'true',
    '__RequestVerificationToken': token,
}

payload = urllib.parse.urlencode(fields).encode('utf-8')
req = urllib.request.Request(base + '/Home/SubmitPostAd', data=payload, method='POST')
req.add_header('Content-Type', 'application/x-www-form-urlencoded')
try:
    with opener.open(req) as resp:
        print('status:', resp.status)
        print(resp.read().decode('utf-8'))
except urllib.error.HTTPError as e:
    print('error status:', e.code)
    print(e.read().decode('utf-8'))
except Exception as e:
    import traceback
    traceback.print_exc()
