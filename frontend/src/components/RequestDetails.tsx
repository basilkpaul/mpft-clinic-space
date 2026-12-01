import type { ReactNode } from 'react';
import type { RequestDetail } from '../api/types';
import { formatDateTime, formatRange } from '../lib/format';
import { StatusTag } from './StatusTag';

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid gap-1 border-b border-nhs-grey-4 py-3 last:border-b-0 sm:grid-cols-[14rem_1fr] sm:gap-6">
      <dt className="font-semibold">{label}</dt>
      <dd className="break-words">{children}</dd>
    </div>
  );
}

const yesNo = (value: boolean) => (value ? 'Yes' : 'No');

export function RequestDetails({ request }: { request: RequestDetail }) {
  return (
    <div className="space-y-6">
      <section className="card" aria-labelledby="status-heading">
        <h2 id="status-heading" className="mb-2 flex flex-wrap items-center gap-3 text-xl font-bold">
          Status <StatusTag status={request.status} />
        </h2>
        {request.status === 'Submitted' ? (
          <p className="text-nhs-secondary">Waiting for an administrator to review this request.</p>
        ) : (
          <p>
            {request.status} by <strong>{request.decidedByName}</strong> on {formatDateTime(request.decidedAtUtc)}.
            {request.decisionComment && (
              <span className="mt-2 block border-l-4 border-nhs-grey-4 pl-3">“{request.decisionComment}”</span>
            )}
          </p>
        )}
      </section>

      <section className="card" aria-labelledby="details-heading">
        <h2 id="details-heading" className="mb-2 text-xl font-bold">
          Request details
        </h2>
        <dl>
          <Row label="Requester">
            {request.requesterName}
            <span className="block text-nhs-secondary">{request.requesterEmail}</span>
          </Row>
          <Row label="Cost code">{request.costCode}</Row>
          <Row label="Budget holder">
            {request.budgetHolderName}
            <span className="block text-nhs-secondary">{request.budgetHolderEmail}</span>
          </Row>
          <Row label="Location">
            {request.location.buildingName}
            <span className="block text-nhs-secondary">
              {request.location.siteName}, {request.location.regionName}
            </span>
          </Row>
          <Row label="When">{formatRange(request.startUtc, request.endUtc)}</Row>
          <Row label="Sink required">{yesNo(request.sinkRequired)}</Row>
          <Row label="Clinical couch required">{yesNo(request.clinicalCouchRequired)}</Row>
          <Row label="Other requirements">
            {request.additionalRequirements ? (
              <span className="whitespace-pre-wrap">{request.additionalRequirements}</span>
            ) : (
              <span className="text-nhs-secondary">None</span>
            )}
          </Row>
          <Row label="Terms accepted">{formatDateTime(request.termsAcceptedAtUtc)}</Row>
          <Row label="Submitted">{formatDateTime(request.createdAtUtc)}</Row>
          <Row label="Last updated">{formatDateTime(request.updatedAtUtc)}</Row>
        </dl>
      </section>

      <section className="card" aria-labelledby="history-heading">
        <h2 id="history-heading" className="mb-4 text-xl font-bold">
          History
        </h2>
        <ol className="space-y-4 border-l-4 border-nhs-grey-4 pl-5">
          {request.history.map((h, i) => (
            <li key={i}>
              <p className="font-semibold">
                {h.toStatus} by {h.changedByName}
              </p>
              <p className="text-sm text-nhs-secondary">{formatDateTime(h.changedAtUtc)}</p>
              {h.comment && <p className="mt-1">“{h.comment}”</p>}
            </li>
          ))}
        </ol>
      </section>
    </div>
  );
}
