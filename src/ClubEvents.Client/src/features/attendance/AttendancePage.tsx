import ServiceStatus from '../../components/ServiceStatus';

export default function AttendancePage() {
  return <>
    <p className="eyebrow">On the day</p>
    <h1>Welcome everyone.<br />Make it count.</h1>
    <p className="intro">A simple home for check-in sessions and event attendance.</p>
    <ServiceStatus service="Attendance" />
    <aside className="next"><span className="tag">Coming next</span><p>Open a session, check in attendees, and close the session.</p></aside>
  </>;
}
