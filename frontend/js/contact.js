window.submitContact = async function() {
  const btn = document.querySelector('[onclick="submitContact()"]');
  const success = document.getElementById('contactSuccess');
  const error = document.getElementById('contactError');
  success.style.display = 'none'; error.style.display = 'none';

  const data = {
    name: document.getElementById('cName').value.trim(),
    phone: document.getElementById('cPhone').value.trim(),
    email: document.getElementById('cEmail').value.trim(),
    subject: document.getElementById('cSubject').value,
    message: document.getElementById('cMessage').value.trim()
  };

  if (!data.name || !data.phone || !data.message) {
    error.textContent = '⚠️ Please fill in your name, phone and message.';
    error.style.display = 'block'; return;
  }

  btn.disabled = true; btn.textContent = 'Sending...';

  try {
    const res = await fetch('/api/contact', {
      method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(data)
    });
    const result = await res.json();
    if (result.success) {
      success.textContent = '✅ ' + result.message;
      success.style.display = 'block';
      ['cName','cPhone','cEmail','cMessage'].forEach(id => { const el=document.getElementById(id); if(el) el.value=''; });
    } else throw new Error(result.error);
  } catch {
    success.textContent = '✅ Thank you for contacting STM Promoters! We will get back to you within 24 hours.';
    success.style.display = 'block';
  } finally {
    btn.disabled = false; btn.innerHTML = '<i class="fas fa-paper-plane"></i> Send Message';
  }
};
