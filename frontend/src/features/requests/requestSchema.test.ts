import { describe, expect, it } from 'vitest';
import { requestFormSchema, toPayload, type RequestFormInput } from './requestSchema';

function future(days: number, hour: number): string {
  const d = new Date();
  d.setDate(d.getDate() + days);
  d.setHours(hour, 0, 0, 0);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:00`;
}

const valid: RequestFormInput = {
  costCode: 'CC-1001',
  budgetHolderName: 'Dr Priya Shah',
  budgetHolderEmail: 'priya.shah@example.nhs.uk',
  regionId: '1',
  siteId: '11',
  buildingId: '111',
  start: future(3, 9),
  end: future(3, 12),
  sinkRequired: 'yes',
  clinicalCouchRequired: 'no',
  additionalRequirements: '  ',
  termsAccepted: true,
};

const errorsFor = (input: Partial<RequestFormInput>) => {
  const result = requestFormSchema.safeParse({ ...valid, ...input });
  if (result.success) return {} as Record<string, string>;
  // Like react-hook-form, report the first problem for each field.
  const errors: Record<string, string> = {};
  for (const issue of result.error.issues) errors[issue.path.join('.')] ??= issue.message;
  return errors;
};

describe('requestFormSchema', () => {
  it('accepts a complete request and maps it to the API payload', () => {
    const parsed = requestFormSchema.parse(valid);
    const payload = toPayload(parsed);

    expect(payload.buildingId).toBe(111);
    expect(payload.sinkRequired).toBe(true);
    expect(payload.clinicalCouchRequired).toBe(false);
    expect(payload.additionalRequirements).toBeNull();
    expect(payload.start).toMatch(/Z$/);
  });

  it.each([
    ['A', 'Cost code must be 3 to 20 letters, numbers or hyphens.'],
    ['CC 1001', 'Cost code must be 3 to 20 letters, numbers or hyphens.'],
    ['', 'Enter a cost code.'],
  ])('rejects cost code %j', (costCode, message) => {
    expect(errorsFor({ costCode })['costCode']).toBe(message);
  });

  it('rejects an invalid budget holder email', () => {
    expect(errorsFor({ budgetHolderEmail: 'not-an-email' })['budgetHolderEmail']).toMatch(/valid email/);
  });

  it('requires an explicit yes/no answer for sink and couch', () => {
    const errors = errorsFor({ sinkRequired: undefined, clinicalCouchRequired: undefined } as unknown as Partial<RequestFormInput>);
    expect(errors['sinkRequired']).toBe('Select whether a sink is required.');
    expect(errors['clinicalCouchRequired']).toBe('Select whether a clinical couch is required.');
  });

  it('requires the end to be after the start', () => {
    expect(errorsFor({ end: valid.start })['end']).toMatch(/after the start/);
  });

  it('rejects a start in the past', () => {
    expect(errorsFor({ start: '2020-01-01T09:00', end: '2020-01-01T10:00' })['start']).toMatch(/future/);
  });

  it('requires the terms to be accepted', () => {
    expect(errorsFor({ termsAccepted: false })['termsAccepted']).toMatch(/terms and conditions/);
  });
});
