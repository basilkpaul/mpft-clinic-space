import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { mockApi, regions, renderRoutes, requester } from '../test/utils';
import { NewRequestPage } from './NewRequestPage';

function setup() {
  const calls = mockApi((url, init) => {
    if (url === '/api/auth/me') return { status: 200, body: requester };
    if (url === '/api/locations') return { status: 200, body: regions };
    if (url === '/api/requests' && init?.method === 'POST') {
      return { status: 201, body: { id: 77, reference: 'CSR-000077' } };
    }
    return undefined;
  });
  const rendered = renderRoutes(
    [
      { path: '/requests/new', element: <NewRequestPage /> },
      { path: '/requests', element: <p>My requests page</p> },
    ],
    '/requests/new',
  );
  return { calls, ...rendered };
}

describe('NewRequestPage', () => {
  it('shows the requester details from their account', async () => {
    setup();
    expect(await screen.findByTestId('requester-name')).toHaveTextContent('Riley Green');
    expect(screen.getByTestId('requester-email')).toHaveTextContent('riley.green@example.nhs.uk');
  });

  it('enables site and building only after their parent is chosen and resets them when the parent changes', async () => {
    const user = userEvent.setup();
    setup();

    const region = await screen.findByLabelText('Region');
    const site = screen.getByLabelText('Site');
    const building = screen.getByLabelText('Building');
    expect(site).toBeDisabled();
    expect(building).toBeDisabled();

    await user.selectOptions(region, 'Shropshire');
    expect(site).toBeEnabled();
    expect(within(site).getAllByRole('option')).toHaveLength(3);

    await user.selectOptions(site, 'Oswestry Community Clinic');
    await user.selectOptions(building, 'Sycamore House');
    expect(building).toHaveValue('112');

    await user.selectOptions(region, 'Staffordshire');
    expect(site).toHaveValue('');
    expect(building).toHaveValue('');
    expect(building).toBeDisabled();
  });

  it('lists every problem in an error summary when submitted empty', async () => {
    const user = userEvent.setup();
    const { calls } = setup();

    await user.click(await screen.findByRole('button', { name: 'Submit request' }));

    const summary = await screen.findByRole('alert');
    expect(within(summary).getByText('There is a problem')).toBeInTheDocument();
    expect(within(summary).getByRole('link', { name: 'Enter a cost code.' })).toBeInTheDocument();
    expect(within(summary).getByRole('link', { name: 'Select a region.' })).toBeInTheDocument();
    expect(within(summary).getByRole('link', { name: /accept the terms/ })).toBeInTheDocument();
    expect(summary).toHaveFocus();
    expect(calls.some((c) => c.init?.method === 'POST')).toBe(false);
  });

  it('submits a valid request with the anti-forgery header and returns to My requests', async () => {
    const user = userEvent.setup();
    const { calls, router } = setup();

    await user.type(await screen.findByLabelText('Cost code', { exact: false }), 'CC-1001');
    await user.type(screen.getByLabelText('Budget holder name'), 'Dr Priya Shah');
    await user.type(screen.getByLabelText('Budget holder email address'), 'priya.shah@example.nhs.uk');
    await user.selectOptions(screen.getByLabelText('Region'), 'Shropshire');
    await user.selectOptions(screen.getByLabelText('Site'), 'Oswestry Community Clinic');
    await user.selectOptions(screen.getByLabelText('Building'), 'Beech House');
    await user.type(screen.getByLabelText('Start date and time'), '2099-03-01T09:00');
    await user.type(screen.getByLabelText('End date and time'), '2099-03-01T11:30');
    await user.click(within(screen.getByRole('group', { name: 'Is a sink required?' })).getByLabelText('Yes'));
    await user.click(within(screen.getByRole('group', { name: 'Is a clinical couch required?' })).getByLabelText('No'));
    await user.click(screen.getByLabelText(/I have read and accept/));
    await user.click(screen.getByRole('button', { name: 'Submit request' }));

    expect(await screen.findByText('My requests page')).toBeInTheDocument();
    expect(router.state.location.state).toEqual({ createdReference: 'CSR-000077', createdId: 77 });

    const post = calls.find((c) => c.init?.method === 'POST')!;
    const headers = post.init!.headers as Record<string, string>;
    expect(headers['X-Requested-With']).toBe('XMLHttpRequest');
    const body = JSON.parse(post.init!.body as string);
    expect(body).toMatchObject({
      costCode: 'CC-1001',
      buildingId: 111,
      sinkRequired: true,
      clinicalCouchRequired: false,
      additionalRequirements: null,
      termsAccepted: true,
    });
  });
});
