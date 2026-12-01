import { z } from 'zod';
import type { CreateRequestPayload } from '../../api/types';
import { localInputToIso } from '../../lib/format';

// Mirrors the server-side rules in CreateRequestValidator.cs. The server remains the source of truth.
const costCodePattern = /^[A-Za-z0-9][A-Za-z0-9-]{1,18}[A-Za-z0-9]$/;
const emailPattern = /^[^\s@<>]+@[^\s@<>]+\.[^\s@<>]+$/;
const yesNo = (message: string) => z.enum(['yes', 'no'], { error: message });

export const requestFormSchema = z
  .object({
    costCode: z
      .string()
      .trim()
      .min(1, 'Enter a cost code.')
      .regex(costCodePattern, 'Cost code must be 3 to 20 letters, numbers or hyphens.'),
    budgetHolderName: z
      .string()
      .trim()
      .min(1, "Enter the budget holder's name.")
      .max(100, 'Budget holder name must be 100 characters or fewer.'),
    budgetHolderEmail: z
      .string()
      .trim()
      .min(1, "Enter the budget holder's email address.")
      .max(254, 'Email address must be 254 characters or fewer.')
      .regex(emailPattern, 'Enter a valid email address, like name@example.nhs.uk.'),
    regionId: z.string().min(1, 'Select a region.'),
    siteId: z.string({ error: 'Select a site.' }).min(1, 'Select a site.'),
    buildingId: z.string({ error: 'Select a building.' }).min(1, 'Select a building.'),
    start: z.string().min(1, 'Enter a start date and time.'),
    end: z.string().min(1, 'Enter an end date and time.'),
    sinkRequired: yesNo('Select whether a sink is required.'),
    clinicalCouchRequired: yesNo('Select whether a clinical couch is required.'),
    additionalRequirements: z.string().max(1000, 'Additional requirements must be 1000 characters or fewer.'),
    termsAccepted: z.boolean().refine((v) => v, 'You must accept the terms and conditions to submit a request.'),
  })
  .superRefine((values, ctx) => {
    const start = values.start ? new Date(values.start) : null;
    const end = values.end ? new Date(values.end) : null;

    if (start && !Number.isNaN(start.getTime()) && start.getTime() <= Date.now()) {
      ctx.addIssue({ code: 'custom', path: ['start'], message: 'Start date and time must be in the future.' });
    }
    if (start && end && end.getTime() <= start.getTime()) {
      ctx.addIssue({ code: 'custom', path: ['end'], message: 'End date and time must be after the start date and time.' });
    }
  });

export type RequestFormInput = z.input<typeof requestFormSchema>;
export type RequestFormValues = z.output<typeof requestFormSchema>;

export const emptyRequestForm: RequestFormInput = {
  costCode: '',
  budgetHolderName: '',
  budgetHolderEmail: '',
  regionId: '',
  siteId: '',
  buildingId: '',
  start: '',
  end: '',
  // Radios intentionally have no default: the requester must make an explicit choice.
  sinkRequired: undefined as unknown as 'yes',
  clinicalCouchRequired: undefined as unknown as 'yes',
  additionalRequirements: '',
  termsAccepted: false,
};

export function toPayload(values: RequestFormValues): CreateRequestPayload {
  return {
    costCode: values.costCode,
    budgetHolderName: values.budgetHolderName,
    budgetHolderEmail: values.budgetHolderEmail,
    buildingId: Number(values.buildingId),
    start: localInputToIso(values.start),
    end: localInputToIso(values.end),
    sinkRequired: values.sinkRequired === 'yes',
    clinicalCouchRequired: values.clinicalCouchRequired === 'yes',
    additionalRequirements: values.additionalRequirements.trim() || null,
    termsAccepted: values.termsAccepted,
  };
}

/** Order used by the error summary so it matches the order of fields on the page. */
export const fieldOrder: (keyof RequestFormInput)[] = [
  'costCode',
  'budgetHolderName',
  'budgetHolderEmail',
  'regionId',
  'siteId',
  'buildingId',
  'start',
  'end',
  'sinkRequired',
  'clinicalCouchRequired',
  'additionalRequirements',
  'termsAccepted',
];
