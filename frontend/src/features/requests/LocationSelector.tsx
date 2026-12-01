import { useEffect } from 'react';
import { useFormContext, useWatch } from 'react-hook-form';
import type { Region } from '../../api/types';
import { SelectField } from '../../components/FormFields';
import type { RequestFormInput } from './requestSchema';

/**
 * Dependent Region → Site → Building selection. Changing a parent clears its children so an
 * invalid combination can never be submitted; only the building id is sent to the API.
 */
export function LocationSelector({ regions }: { regions: Region[] }) {
  const {
    register,
    setValue,
    control,
    formState: { errors, isSubmitted },
  } = useFormContext<RequestFormInput>();
  const regionId = useWatch({ control, name: 'regionId' });
  const siteId = useWatch({ control, name: 'siteId' });

  const region = regions.find((r) => String(r.id) === regionId);
  const site = region?.sites.find((s) => String(s.id) === siteId);

  // Clear children when the parent no longer contains them.
  useEffect(() => {
    if (!region) setValue('siteId', '', { shouldValidate: isSubmitted });
  }, [region, setValue, isSubmitted]);
  useEffect(() => {
    if (!site) setValue('buildingId', '', { shouldValidate: isSubmitted });
  }, [site, setValue, isSubmitted]);

  return (
    <fieldset>
      <legend className="mb-3 text-xl font-bold">Location</legend>
      <SelectField
        id="regionId"
        label="Region"
        placeholder="Select a region"
        error={errors.regionId?.message}
        registration={register('regionId', { onChange: () => setValue('siteId', '') })}
        options={regions.map((r) => ({ value: String(r.id), label: r.name }))}
      />
      <SelectField
        id="siteId"
        label="Site"
        placeholder={region ? 'Select a site' : 'Select a region first'}
        disabled={!region}
        error={errors.siteId?.message}
        registration={register('siteId', { onChange: () => setValue('buildingId', '') })}
        options={(region?.sites ?? []).map((s) => ({ value: String(s.id), label: s.name }))}
      />
      <SelectField
        id="buildingId"
        label="Building"
        placeholder={site ? 'Select a building' : 'Select a site first'}
        disabled={!site}
        error={errors.buildingId?.message}
        registration={register('buildingId')}
        options={(site?.buildings ?? []).map((b) => ({ value: String(b.id), label: b.name }))}
      />
    </fieldset>
  );
}
