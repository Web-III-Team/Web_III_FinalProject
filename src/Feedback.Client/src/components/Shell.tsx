import type { ReactNode } from 'react';
import { NavLink } from 'react-router-dom';
import { useAuth } from '../auth/AuthContext';

export interface NavEntry { to: string; label: string; icon: string }
export interface PageHeading { eyebrow: string; title: string; description: string }

/** The shared Club Events layout: same sidebar, top bar, heading and footer as the Clubs & Events client. */
export function Shell({ service, nav, crumb, heading, children }: {
  service: string;
  nav: NavEntry[];
  crumb: string;
  heading: PageHeading;
  children: ReactNode;
}) {
  return <div className="app-shell">
    <a className="skip-link" href="#main-content" onClick={(event) => { event.preventDefault(); document.getElementById('main-content')?.focus(); }}>Skip to workspace</a>
    <aside className="sidebar">
      <a className="brand" href="/" aria-label="Club Events home"><span className="brand-mark">ce<span>.</span></span><span>Club Events<small>John Abbott College</small></span></a>
      <p className="nav-label">{service.toUpperCase()}</p>
      <nav aria-label="Workspace">
        {nav.map(item => (
          <NavLink key={item.to} to={item.to} className={({ isActive }) => `nav-item ${isActive ? 'selected' : ''}`}>
            <span aria-hidden="true">{item.icon}</span>{item.label}<span className="nav-arrow" aria-hidden="true">↗</span>
          </NavLink>
        ))}
      </nav>
      <div className="sidebar-note"><span className="small-orbit" aria-hidden="true">✳</span><p>Good things start<br />with your community.</p><small>Make room for the next idea.</small></div>
      <p className="sidebar-footer">CAMPUS LIFE, CONNECTED.</p>
    </aside>
    <div className="main-shell">
      <header className="topbar">
        <span className="breadcrumb">Workspace <span aria-hidden="true">/</span> <strong>{crumb}</strong></span>
        <AccountArea />
      </header>
      <main id="main-content" tabIndex={-1}>
        <div className="page-heading">
          <div><p className="eyebrow">{heading.eyebrow}</p><h1>{heading.title}</h1><p className="heading-description">{heading.description}</p></div>
          <div className="heading-art" aria-hidden="true"><span>✳</span></div>
        </div>
        {children}
        <footer className="workspace-footer"><span>Club Events</span><span>Built for the people who bring campus together.</span></footer>
      </main>
    </div>
  </div>;
}

function AccountArea() {
  const { status, account, signOut } = useAuth();
  if (status !== 'signed-in' || !account) return <span className="campus-tag">John Abbott · Campus life</span>;
  return <div className="account">
    <span className="avatar" aria-hidden="true">{account.email.charAt(0).toUpperCase()}</span>
    <span className="account-name">{account.email}<small>{account.role || 'Account access pending'}</small></span>
    <button className="button ghost" onClick={() => void signOut()}>Sign out</button>
  </div>;
}

/** Inline loading indicator. */
export function Loading({ label }: { label: string }) {
  return <div className="loading-row" role="status"><span className="spinner" aria-hidden="true" />{label}</div>;
}
