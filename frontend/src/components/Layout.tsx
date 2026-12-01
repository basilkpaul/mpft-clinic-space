import { Link, NavLink, Outlet, useNavigate } from 'react-router';
import { useLogout, useMe } from '../api/hooks';

function NavItem({ to, children }: { to: string; children: string }) {
  return (
    <NavLink
      to={to}
      end
      className={({ isActive }) =>
        `block border-b-4 px-1 py-3 font-semibold text-white hover:underline ${isActive ? 'border-white' : 'border-transparent'}`
      }
    >
      {children}
    </NavLink>
  );
}

export function Layout() {
  const { data: user } = useMe();
  const logout = useLogout();
  const navigate = useNavigate();

  return (
    <div className="flex min-h-screen flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-50 focus:p-2">
        Skip to main content
      </a>

      <header className="bg-nhs-blue text-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-4 py-4">
          <Link to="/" className="flex items-center gap-3 text-white no-underline">
            <span className="rounded bg-white px-2 py-0.5 text-lg font-extrabold tracking-tight text-nhs-blue" aria-hidden="true">
              MPFT
            </span>
            <span className="text-xl font-bold">Clinic Space</span>
          </Link>

          {user && (
            <div className="flex items-center gap-4 text-sm">
              <span>
                <span className="sr-only">Signed in as </span>
                <strong>{user.fullName}</strong>
                <span className="ml-2 rounded bg-nhs-dark-blue px-2 py-0.5">{user.role}</span>
              </span>
              <button
                type="button"
                className="font-semibold text-white underline hover:no-underline"
                onClick={() => logout.mutate(undefined, { onSettled: () => navigate('/login', { replace: true }) })}
              >
                Sign out
              </button>
            </div>
          )}
        </div>

        {user && (
          <nav aria-label="Primary" className="border-t border-white/20">
            <ul className="mx-auto flex max-w-6xl gap-6 px-4">
              {user.role === 'Requester' ? (
                <>
                  <li><NavItem to="/requests">My requests</NavItem></li>
                  <li><NavItem to="/requests/new">New request</NavItem></li>
                </>
              ) : (
                <li><NavItem to="/admin/requests">All requests</NavItem></li>
              )}
            </ul>
          </nav>
        )}
      </header>

      <main id="main" tabIndex={-1} className="mx-auto w-full max-w-6xl flex-1 px-4 py-8 focus:outline-none">
        <Outlet />
      </main>

      <footer className="border-t-4 border-nhs-blue bg-nhs-grey-4/40">
        <div className="mx-auto max-w-6xl px-4 py-6 text-sm text-nhs-secondary">
          Midlands Partnership University NHS Foundation Trust · MPFT Clinic Space (practical exercise)
        </div>
      </footer>
    </div>
  );
}
