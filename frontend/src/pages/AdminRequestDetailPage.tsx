import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { ApiError } from '../api/client';
import { useDecideRequest, useRequest } from '../api/hooks';
import { Banner } from '../components/Banner';
import { ErrorPanel } from '../components/ErrorPanel';
import { LoadingPanel } from '../components/LoadingPanel';
import { PageHeading } from '../components/PageHeading';
import { RequestDetails } from '../components/RequestDetails';

type Decision = 'accept' | 'reject';

export function AdminRequestDetailPage() {
  const id = Number(useParams().id);
  const { data, isPending, error } = useRequest(id);
  const decide = useDecideRequest(id);
  const [comment, setComment] = useState('');
  const [commentError, setCommentError] = useState<string | null>(null);
  const [outcome, setOutcome] = useState<{ decision: Decision; email: string } | null>(null);

  const submit = (decision: Decision) => {
    setOutcome(null);
    if (decision === 'reject' && !comment.trim()) {
      setCommentError('Enter a reason for rejecting the request.');
      document.getElementById('decision-comment')?.focus();
      return;
    }
    setCommentError(null);
    decide.mutate(
      { decision, comment },
      {
        onSuccess: (updated) => {
          setOutcome({ decision, email: updated.requesterEmail });
          setComment('');
        },
        onError: (err) => {
          if (err instanceof ApiError && err.fieldErrors.comment?.[0]) {
            setCommentError(err.fieldErrors.comment[0]);
          }
        },
      },
    );
  };

  const decideError = decide.error && !(decide.error instanceof ApiError && decide.error.fieldErrors.comment) ? decide.error : null;

  return (
    <div className="max-w-4xl">
      <Link to="/admin/requests" className="link mb-4 inline-block">
        ‹ Back to all requests
      </Link>
      {isPending && <LoadingPanel label="Loading request" />}
      {error && <ErrorPanel error={error} />}
      {data && (
        <>
          <PageHeading title={`Review ${data.reference}`} caption="Review request">
            {data.reference}
          </PageHeading>

          {outcome && (
            <Banner tone="success" title={`Request ${outcome.decision === 'accept' ? 'accepted' : 'rejected'}`} focus>
              An email notification has been sent to {outcome.email}.
            </Banner>
          )}
          {decideError && (
            <Banner tone="error" title="The decision could not be saved" focus>
              {decideError.message}
            </Banner>
          )}

          {data.status === 'Submitted' && (
            <section className="card mb-6 border-t-8 border-t-nhs-blue" aria-labelledby="decision-heading">
              <h2 id="decision-heading" className="mb-2 text-xl font-bold">
                Make a decision
              </h2>
              <p className="mb-4 text-nhs-secondary">
                The requester will be emailed with the outcome and any comment you add.
              </p>
              <div className={`mb-6 ${commentError ? 'border-l-4 border-nhs-red pl-4' : ''}`}>
                <label htmlFor="decision-comment" className="mb-1 block font-semibold">
                  Comment for the requester
                </label>
                <p id="decision-comment-hint" className="mb-2 text-nhs-secondary">
                  Optional when accepting. Required when rejecting.
                </p>
                {commentError && (
                  <p id="decision-comment-error" className="mb-2 font-semibold text-nhs-red">
                    <span className="sr-only">Error:</span> {commentError}
                  </p>
                )}
                <textarea
                  id="decision-comment"
                  rows={3}
                  maxLength={500}
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                  aria-invalid={commentError ? true : undefined}
                  aria-describedby={`decision-comment-hint${commentError ? ' decision-comment-error' : ''}`}
                  className={`field-input ${commentError ? 'field-input-error' : ''}`}
                />
              </div>
              <div className="flex flex-wrap gap-4">
                <button type="button" className="btn-primary" disabled={decide.isPending} onClick={() => submit('accept')}>
                  Accept request
                </button>
                <button type="button" className="btn-warning" disabled={decide.isPending} onClick={() => submit('reject')}>
                  Reject request
                </button>
              </div>
            </section>
          )}

          <RequestDetails request={data} />
        </>
      )}
    </div>
  );
}
