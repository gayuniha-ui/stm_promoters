const properties = [
  {
    title: 'Premium Plots',
    location: 'Saravanampatti',
    price: '₹17 Lakhs/cent',
    type: 'DTCP Approved',
  },
  {
    title: 'Luxury Villa',
    location: 'Ganapathy',
    price: '₹1.2 Cr',
    type: 'Ready to Move',
  },
  {
    title: 'Modern Apartment',
    location: 'Peelamedu',
    price: '₹78 Lakhs',
    type: '2 BHK',
  },
];

const reasons = [
  { title: 'Transparency', text: 'We offer our services in an open way without anything to hide.' },
  { title: 'Clarity', text: 'We provide clear guidance and valuable advice for every customer.' },
  { title: 'Efficiency', text: 'We make the best use of time and resources to speed up the process.' },
  { title: 'Accountability', text: 'We take complete responsibility for every property journey.' },
];

const testimonials = [
  {
    name: 'Rajesh',
    place: 'Saravanampatti',
    text: 'I bought a villa from STM Promoters. Loved their professionalism and the team.',
  },
  {
    name: 'Thangavel',
    place: 'Ganapathy',
    text: 'They understood our needs and helped us find the perfect home quickly.',
  },
];

function App() {
  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="container topbar-inner">
          <span><i className="fas fa-phone-alt"></i> +91 9442868876</span>
          <span><i className="fas fa-map-marker-alt"></i> Elango Street, Saravanampatti, Coimbatore</span>
        </div>
      </header>

      <nav className="navbar">
        <div className="container nav-inner">
          <a className="brand" href="#">STM <span>Promoters</span></a>
          <div className="nav-links">
            <a href="#properties">Home</a>
            <a href="#properties">Properties</a>
            <a href="#services">Services</a>
            <a href="#contact">Contact</a>
          </div>
        </div>
      </nav>

      <main>
        <section className="hero">
          <div className="container hero-grid">
            <div>
              <p className="eyebrow">Trusted Since 1994</p>
              <h1>Find Your Dream Property in Coimbatore</h1>
              <p className="hero-copy">
                Buy, Sell &amp; Rent land and homes with confidence. Over 30 years of trusted real estate expertise.
              </p>
              <div className="hero-actions">
                <a className="btn btn-primary" href="#properties">Browse Properties</a>
                <a className="btn btn-secondary" href="#contact">Post Free Ad</a>
              </div>
              <div className="hero-stats">
                <div className="stat"><span className="num">30+</span><span>Years Exp.</span></div>
                <div className="stat"><span className="num">1284</span><span>Properties Bought</span></div>
                <div className="stat"><span className="num">2354</span><span>Properties Sold</span></div>
              </div>
            </div>
            <div className="hero-card">
              <h3>Why Clients Choose Us</h3>
              <ul>
                <li>30+ Years Experience</li>
                <li>Trusted Local Guidance</li>
                <li>Fast Property Matching</li>
              </ul>
            </div>
          </div>
        </section>

        <section id="properties" className="section">
          <div className="container">
            <div className="section-heading">
              <p className="eyebrow">Fresh Listings</p>
              <h2>Featured Properties</h2>
            </div>
            <div className="card-grid">
              {properties.map((item) => (
                <article key={item.title} className="card">
                  <div className="card-badge">{item.type}</div>
                  <h3>{item.title}</h3>
                  <p>{item.location}</p>
                  <strong>{item.price}</strong>
                </article>
              ))}
            </div>
          </div>
        </section>

        <section id="services" className="section alt-section">
          <div className="container services-grid">
            <div>
              <p className="eyebrow">What We Do</p>
              <h2>Services We Offer</h2>
              <p>
                We truly care about our users and our product. We help people buy, sell, and rent land and homes in Coimbatore with confidence.
              </p>
            </div>
            <div className="stats-box">
              <div><strong>1284+</strong><span>Properties Bought</span></div>
              <div><strong>2354+</strong><span>Properties Sold</span></div>
              <div><strong>30+</strong><span>Years of Trust</span></div>
            </div>
          </div>
        </section>

        <section className="section">
          <div className="container">
            <div className="section-heading">
              <p className="eyebrow">Our Values</p>
              <h2>Why People Trust STM Promoters</h2>
            </div>
            <div className="card-grid reasons-grid">
              {reasons.map((item) => (
                <article key={item.title} className="card">
                  <h3>{item.title}</h3>
                  <p>{item.text}</p>
                </article>
              ))}
            </div>
          </div>
        </section>

        <section className="section alt-section">
          <div className="container">
            <div className="section-heading">
              <p className="eyebrow">Client Stories</p>
              <h2>Happy Clients, Smooth Journeys</h2>
            </div>
            <div className="card-grid">
              {testimonials.map((item) => (
                <article key={item.name} className="card quote-card">
                  <p>“{item.text}”</p>
                  <strong>{item.name}</strong>
                  <span>{item.place}</span>
                </article>
              ))}
            </div>
          </div>
        </section>
      </main>

      <footer id="contact" className="footer">
        <div className="container footer-grid">
          <div>
            <h3>STM Promoters</h3>
            <p>Elango Street, Saravanampatti, Coimbatore, Tamil Nadu.</p>
          </div>
          <div>
            <h3>Contact</h3>
            <p>+91 9442868876</p>
            <p>stmpromoters@gmail.com</p>
          </div>
        </div>
      </footer>
    </div>
  );
}

export default App;
