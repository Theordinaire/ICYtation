import { api, session } from './api.js';

if (session.isLoggedIn) window.location.replace('/app.html');

const form = document.querySelector('#auth-form');
const error = document.querySelector('#auth-error');
const tabs = document.querySelectorAll('[data-mode]');
const submit = form.querySelector('button[type=submit]');
let mode = 'login';

tabs.forEach((tab) => tab.addEventListener('click', () => {
  mode = tab.dataset.mode;
  tabs.forEach((t) => t.classList.toggle('active', t === tab));
  submit.textContent = mode === 'login' ? 'Se connecter' : "Créer mon compte";
  form.password.autocomplete = mode === 'login' ? 'current-password' : 'new-password';
  error.textContent = '';
}));

form.addEventListener('submit', async (e) => {
  e.preventDefault();
  error.textContent = '';
  submit.disabled = true;
  try {
    const username = form.username.value.trim();
    const password = form.password.value;
    const result = mode === 'login'
      ? await api.login(username, password)
      : await api.register(username, password);
    session.save(result);
    window.location.href = '/app.html';
  } catch (err) {
    error.textContent = err.message;
  } finally {
    submit.disabled = false;
  }
});
