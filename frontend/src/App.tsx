import { createBrowserRouter, RouterProvider } from 'react-router';
import { HomeRedirect, RequireAuth } from './auth/RequireAuth';
import { Layout } from './components/Layout';
import { AdminRequestDetailPage } from './pages/AdminRequestDetailPage';
import { AdminRequestsPage } from './pages/AdminRequestsPage';
import { LoginPage } from './pages/LoginPage';
import { MyRequestsPage } from './pages/MyRequestsPage';
import { NewRequestPage } from './pages/NewRequestPage';
import { NotFoundPage } from './pages/NotFoundPage';
import { RequestDetailPage } from './pages/RequestDetailPage';

const routes = [
  {
    element: <Layout />,
    children: [
      { path: '/', element: <HomeRedirect /> },
      { path: '/login', element: <LoginPage /> },
      { path: '/requests', element: <RequireAuth role="Requester"><MyRequestsPage /></RequireAuth> },
      { path: '/requests/new', element: <RequireAuth role="Requester"><NewRequestPage /></RequireAuth> },
      // Requests can be opened by their owner; administrators are redirected to the review page by link choice.
      { path: '/requests/:id', element: <RequireAuth><RequestDetailPage /></RequireAuth> },
      { path: '/admin/requests', element: <RequireAuth role="Administrator"><AdminRequestsPage /></RequireAuth> },
      { path: '/admin/requests/:id', element: <RequireAuth role="Administrator"><AdminRequestDetailPage /></RequireAuth> },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
];

const router = createBrowserRouter(routes);

export function App() {
  return <RouterProvider router={router} />;
}
