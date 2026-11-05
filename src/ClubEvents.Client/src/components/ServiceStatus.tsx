import { useEffect, useState } from 'react';
import { getHealth, type ServiceName } from '../api/http';

type State = 'loading' | 'available' | 'unavailable';

export default function ServiceStatus({ service }: { service: ServiceName }) {
  const [state, setState] = useState<State>('loading');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let active = true;
    setState('loading');
    const timer = window.setTimeout(() => controller.abort(), 5000);
    getHealth(service, controller.signal)
      .then(() => { if (active) setState('available'); })
      .catch(() => { if (active) setState('unavailable'); })
      .finally(() => window.clearTimeout(timer));
    return () => { active = false; window.clearTimeout(timer); controller.abort(); };
  }, [service, attempt]);

  return <section className="status-card" aria-labelledby="status-heading">
    <div>
      <p className="eyebrow">Connection check</p>
      <h2 id="status-heading">{service} service</h2>
    </div>
    <p className={'status ' + state} role="status" aria-live="polite">
      <span aria-hidden="true" className="status-dot" />
      {state === 'loading' ? 'Checking connection…' : state === 'available' ? 'Connected' : 'Currently unavailable'}
    </p>
    <p className="muted">{state === 'unavailable'
      ? 'We could not reach this service. Start the local service, then try again.'
      : 'This checks the service connection. Registration and check-in features are still being built.'}</p>
    <button className="secondary" disabled={state === 'loading'} onClick={() => setAttempt(value => value + 1)}>
      {state === 'loading' ? 'Checking…' : 'Check again'}
    </button>
  </section>;
}
