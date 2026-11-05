import ServiceStatus from '../../components/ServiceStatus';

export default function RegistrationPage() {
  return <>
    <p className="eyebrow">Before the event</p>
    <h1>A place for every<br />new experience.</h1>
    <p className="intro">Your starting point for event signups and managing your place.</p>
    <ServiceStatus service="Registration" />
    <aside className="next"><span className="tag">Coming next</span><p>Event registration, availability, and cancellation.</p></aside>
  </>;
}
