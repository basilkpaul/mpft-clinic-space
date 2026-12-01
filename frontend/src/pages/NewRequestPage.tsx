import { useMemo, useState } from 'react';
import { FormProvider, useForm, type FieldErrors } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Link, useNavigate } from 'react-router';
import { ApiError } from '../api/client';
import { useCreateRequest, useLocations, useMe } from '../api/hooks';
import { Banner } from '../components/Banner';
import { ErrorPanel } from '../components/ErrorPanel';
import { ErrorSummary, type SummaryError } from '../components/ErrorSummary';
import { TextAreaField, TextField, YesNoField } from '../components/FormFields';
import { LoadingPanel } from '../components/LoadingPanel';
import { PageHeading } from '../components/PageHeading';
import { LocationSelector } from '../features/requests/LocationSelector';
import {
  emptyRequestForm,
  fieldOrder,
  requestFormSchema,
  toPayload,
  type RequestFormInput,
  type RequestFormValues,
} from '../features/requests/requestSchema';
import { nowForDateTimeInput } from '../lib/format';

function toSummary(errors: FieldErrors<RequestFormInput>): SummaryError[] {
  return fieldOrder.flatMap((field) => {
    const message = errors[field]?.message;
    return message ? [{ field, message: String(message) }] : [];
  });
}

export function NewRequestPage() {
  const { data: user } = useMe();
  const locations = useLocations();
  const createRequest = useCreateRequest();
  const navigate = useNavigate();
  const [submitCount, setSubmitCount] = useState(0);
  const minDateTime = useMemo(() => nowForDateTimeInput(), []);

  const form = useForm<RequestFormInput, unknown, RequestFormValues>({
    resolver: zodResolver(requestFormSchema),
    defaultValues: emptyRequestForm,
    mode: 'onSubmit',
    reValidateMode: 'onChange',
  });
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = form;

  const onValid = async (values: RequestFormValues) => {
    try {
      const created = await createRequest.mutateAsync(toPayload(values));
      navigate('/requests', { state: { createdReference: created.reference, createdId: created.id } });
    } catch (error) {
      if (error instanceof ApiError && error.status === 400) {
        // Show server-side validation messages against the matching fields.
        for (const [field, messages] of Object.entries(error.fieldErrors)) {
          const name = (fieldOrder as string[]).includes(field) ? (field as keyof RequestFormInput) : 'root.server';
          setError(name as keyof RequestFormInput, { type: 'server', message: messages[0] });
        }
      }
      setSubmitCount((c) => c + 1);
    }
  };

  if (locations.isPending) return <LoadingPanel label="Loading locations" />;
  if (locations.error) return <ErrorPanel error={locations.error} />;

  const summary = toSummary(errors);
  const serverError =
    createRequest.error && !(createRequest.error instanceof ApiError && createRequest.error.status === 400)
      ? createRequest.error
      : null;

  return (
    <div className="max-w-3xl">
      <Link to="/requests" className="link mb-4 inline-block">
        ‹ Back to my requests
      </Link>
      <PageHeading title="New clinical space request" caption="Clinical space">
        Request a clinical space
      </PageHeading>

      {serverError && (
        <Banner tone="error" title="Your request could not be submitted" focus>
          {serverError.message}
        </Banner>
      )}
      <ErrorSummary errors={summary} focusKey={submitCount} />

      <FormProvider {...form}>
        <form
          noValidate
          onSubmit={handleSubmit(onValid, () => setSubmitCount((c) => c + 1))}
          className="space-y-6"
          aria-describedby={summary.length ? 'error-summary-title' : undefined}
        >
          <section className="card" aria-labelledby="your-details">
            <h2 id="your-details" className="mb-3 text-xl font-bold">
              Your details
            </h2>
            <p className="mb-4 text-nhs-secondary">These come from your account and cannot be changed here.</p>
            <dl className="grid grid-cols-1 gap-x-6 gap-y-2 sm:grid-cols-[10rem_1fr]">
              <dt className="font-semibold">Name</dt>
              <dd data-testid="requester-name">{user?.fullName}</dd>
              <dt className="font-semibold">Email address</dt>
              <dd data-testid="requester-email">{user?.email}</dd>
            </dl>
          </section>

          <section className="card" aria-labelledby="budget">
            <h2 id="budget" className="mb-4 text-xl font-bold">
              Budget
            </h2>
            <TextField
              id="costCode"
              label="Cost code"
              hint="3 to 20 letters, numbers or hyphens, for example CC-1001."
              error={errors.costCode?.message}
              registration={register('costCode')}
              className="max-w-xs uppercase"
              spellCheck={false}
            />
            <TextField
              id="budgetHolderName"
              label="Budget holder name"
              error={errors.budgetHolderName?.message}
              registration={register('budgetHolderName')}
              autoComplete="off"
              className="max-w-md"
            />
            <TextField
              id="budgetHolderEmail"
              label="Budget holder email address"
              type="email"
              error={errors.budgetHolderEmail?.message}
              registration={register('budgetHolderEmail')}
              autoComplete="off"
              className="max-w-md"
              spellCheck={false}
            />
          </section>

          <section className="card">
            <LocationSelector regions={locations.data} />
          </section>

          <section className="card" aria-labelledby="when">
            <h2 id="when" className="mb-4 text-xl font-bold">
              When do you need the space?
            </h2>
            <div className="grid gap-x-6 sm:grid-cols-2">
              <TextField
                id="start"
                label="Start date and time"
                type="datetime-local"
                min={minDateTime}
                error={errors.start?.message}
                registration={register('start')}
              />
              <TextField
                id="end"
                label="End date and time"
                type="datetime-local"
                min={minDateTime}
                error={errors.end?.message}
                registration={register('end')}
              />
            </div>
            <p className="text-sm text-nhs-secondary">Times are UK local time.</p>
          </section>

          <section className="card" aria-labelledby="requirements">
            <h2 id="requirements" className="mb-4 text-xl font-bold">
              Additional requirements
            </h2>
            <YesNoField
              name="sinkRequired"
              legend="Is a sink required?"
              error={errors.sinkRequired?.message}
              registration={register('sinkRequired')}
            />
            <YesNoField
              name="clinicalCouchRequired"
              legend="Is a clinical couch required?"
              error={errors.clinicalCouchRequired?.message}
              registration={register('clinicalCouchRequired')}
            />
            <TextAreaField
              id="additionalRequirements"
              label="Anything else we should know? (optional)"
              hint="For example accessibility needs or equipment. Do not include patient information."
              error={errors.additionalRequirements?.message}
              registration={register('additionalRequirements')}
              maxLength={1000}
            />
          </section>

          <section className="card" aria-labelledby="terms">
            <h2 id="terms" className="mb-3 text-xl font-bold">
              Terms and conditions
            </h2>
            <details className="mb-4">
              <summary className="link cursor-pointer font-semibold">Read the terms and conditions</summary>
              <div className="mt-3 space-y-2 border-l-4 border-nhs-grey-4 pl-4 text-nhs-secondary">
                <p>
                  <strong>Placeholder terms.</strong> By submitting this request you confirm that the space will be used
                  for Trust business, that the budget holder has approved any associated cost, and that you will leave
                  the room clean and ready for the next user.
                </p>
                <p>Requests are not confirmed until accepted by an administrator. You will receive an email when a decision is made.</p>
              </div>
            </details>
            <div className={errors.termsAccepted ? 'border-l-4 border-nhs-red pl-4' : ''}>
              {errors.termsAccepted && (
                <p id="termsAccepted-error" className="mb-2 font-semibold text-nhs-red">
                  <span className="sr-only">Error:</span> {errors.termsAccepted.message}
                </p>
              )}
              <label className="flex cursor-pointer items-start gap-3">
                <input
                  id="termsAccepted"
                  type="checkbox"
                  className="mt-0.5 size-6 shrink-0 accent-nhs-blue"
                  aria-describedby={errors.termsAccepted ? 'termsAccepted-error' : undefined}
                  aria-invalid={errors.termsAccepted ? true : undefined}
                  {...register('termsAccepted')}
                />
                <span>I have read and accept the terms and conditions</span>
              </label>
            </div>
          </section>

          <div className="flex flex-wrap items-center gap-4">
            <button type="submit" className="btn-primary" disabled={isSubmitting}>
              {isSubmitting ? 'Submitting…' : 'Submit request'}
            </button>
            <Link to="/requests" className="link">
              Cancel
            </Link>
          </div>
        </form>
      </FormProvider>
    </div>
  );
}
