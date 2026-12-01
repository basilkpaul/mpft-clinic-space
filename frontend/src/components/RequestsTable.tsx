
import { Link } from 'react-router';
import type { RequestSummary } from '../api/types';
import { formatDateTime, formatRange } from '../lib/format';
import { StatusTag } from './StatusTag';

interface Props {
  requests: RequestSummary[];
  detailPath: (id: number) => string;
  caption: string;
  showRequester?: boolean;
}

export function RequestsTable({ requests, detailPath, caption, showRequester = false }: Props) {
  return (
    <div className="overflow-x-auto rounded border border-nhs-grey-4 bg-white">
      <table className="w-full border-collapse text-left">
        <caption className="sr-only">{caption}</caption>
        <thead className="border-b-2 border-nhs-text">
          <tr>
            <th scope="col" className="px-4 py-3">Reference</th>
            {showRequester && <th scope="col" className="px-4 py-3">Requester</th>}
            <th scope="col" className="px-4 py-3">Location</th>
            <th scope="col" className="px-4 py-3">When</th>
            <th scope="col" className="px-4 py-3">Status</th>
            <th scope="col" className="px-4 py-3">Submitted</th>
          </tr>
        </thead>
        <tbody>
          {requests.map((r) => (
            <tr key={r.id} className="border-b border-nhs-grey-4 align-top last:border-b-0 hover:bg-nhs-grey-5">
              <td className="px-4 py-3">
                <Link to={detailPath(r.id)} className="link whitespace-nowrap font-semibold">
                  {r.reference}
                </Link>
              </td>
              {showRequester && (
                <td className="px-4 py-3">
                  {r.requesterName}
                  <span className="block text-sm text-nhs-secondary">{r.requesterEmail}</span>
                </td>
              )}
              <td className="px-4 py-3">
                {r.location.buildingName}
                <span className="block text-sm text-nhs-secondary">
                  {r.location.siteName}, {r.location.regionName}
                </span>
              </td>
              <td className="px-4 py-3">{formatRange(r.startUtc, r.endUtc)}</td>
              <td className="px-4 py-3">
                <StatusTag status={r.status} />
              </td>
              <td className="px-4 py-3 text-sm text-nhs-secondary">{formatDateTime(r.createdAtUtc)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
