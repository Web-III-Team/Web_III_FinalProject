// Test-only entry: not imported by index.html and excluded from the production Vite bundle.
import { createRoot } from 'react-dom/client';
import { WorkspaceApp } from '../src/App';
import { createWorkspaceApi } from '../src/api/client';
import type { Role } from '../src/api/types';
import '../src/styles.css';

const role = new URLSearchParams(window.location.search).get('role');
const actor = { id: '11111111-1111-4111-8111-111111111111', email: 'fixture@example.test', role: (role === 'student' || role === 'organizer' ? role : 'staff') as Role };
createRoot(document.getElementById('root')!).render(<WorkspaceApp actor={actor} api={createWorkspaceApi(async () => 'fixture-token')} />);
