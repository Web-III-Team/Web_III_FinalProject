import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';
import { AuthProvider } from './auth/AuthProvider';
import './styles.css';
import ConsentPage from './auth/ConsentPage';

createRoot(document.getElementById('root')!).render(<StrictMode>{window.location.pathname === '/oauth/consent'
  ? <ConsentPage /> : <AuthProvider><App /></AuthProvider>}</StrictMode>);
