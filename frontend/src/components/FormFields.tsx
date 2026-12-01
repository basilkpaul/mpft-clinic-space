import type { ReactNode } from 'react';
import type { UseFormRegisterReturn } from 'react-hook-form';
import { describedBy } from '../lib/aria';

interface FieldShellProps {
  id: string;
  label: ReactNode;
  hint?: ReactNode;
  error?: string;
  children: ReactNode;
}

/** Label, hint and error wiring shared by every input (aria-describedby links them for screen readers). */
export function FieldShell({ id, label, hint, error, children }: FieldShellProps) {
  return (
    <div className={`mb-6 ${error ? 'border-l-4 border-nhs-red pl-4' : ''}`}>
      <label htmlFor={id} className="mb-1 block font-semibold">
        {label}
      </label>
      {hint && (
        <p id={`${id}-hint`} className="mb-2 text-nhs-secondary">
          {hint}
        </p>
      )}
      {error && (
        <p id={`${id}-error`} className="mb-2 font-semibold text-nhs-red">
          <span className="sr-only">Error:</span> {error}
        </p>
      )}
      {children}
    </div>
  );
}


interface TextFieldProps {
  id: string;
  label: string;
  hint?: string;
  error?: string;
  registration: UseFormRegisterReturn;
  type?: 'text' | 'email' | 'password' | 'datetime-local';
  autoComplete?: string;
  className?: string;
  min?: string;
  spellCheck?: boolean;
}

export function TextField({ id, label, hint, error, registration, type = 'text', autoComplete, className = '', min, spellCheck }: TextFieldProps) {
  return (
    <FieldShell id={id} label={label} hint={hint} error={error}>
      <input
        id={id}
        type={type}
        autoComplete={autoComplete}
        min={min}
        spellCheck={spellCheck}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        className={`field-input ${error ? 'field-input-error' : ''} ${className}`}
        {...registration}
      />
    </FieldShell>
  );
}

interface TextAreaFieldProps {
  id: string;
  label: string;
  hint?: string;
  error?: string;
  registration: UseFormRegisterReturn;
  rows?: number;
  maxLength?: number;
}

export function TextAreaField({ id, label, hint, error, registration, rows = 4, maxLength }: TextAreaFieldProps) {
  return (
    <FieldShell id={id} label={label} hint={hint} error={error}>
      <textarea
        id={id}
        rows={rows}
        maxLength={maxLength}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        className={`field-input ${error ? 'field-input-error' : ''}`}
        {...registration}
      />
    </FieldShell>
  );
}

interface YesNoFieldProps {
  name: string;
  legend: string;
  hint?: string;
  error?: string;
  registration: UseFormRegisterReturn;
}

/** Yes / No radios in a fieldset with a legend, so the question is announced with each option. */
export function YesNoField({ name, legend, hint, error, registration }: YesNoFieldProps) {
  return (
    <fieldset
      className={`mb-6 ${error ? 'border-l-4 border-nhs-red pl-4' : ''}`}
      aria-describedby={describedBy(name, hint, error)}
    >
      <legend className="mb-1 font-semibold">{legend}</legend>
      {hint && (
        <p id={`${name}-hint`} className="mb-2 text-nhs-secondary">
          {hint}
        </p>
      )}
      {error && (
        <p id={`${name}-error`} className="mb-2 font-semibold text-nhs-red">
          <span className="sr-only">Error:</span> {error}
        </p>
      )}
      <div className="flex gap-6">
        {(['yes', 'no'] as const).map((value, index) => (
          <label key={value} className="flex cursor-pointer items-center gap-2 text-base">
            <input
              type="radio"
              id={index === 0 ? name : `${name}-${value}`}
              value={value}
              className="size-6 accent-nhs-blue"
              {...registration}
            />
            {value === 'yes' ? 'Yes' : 'No'}
          </label>
        ))}
      </div>
    </fieldset>
  );
}

interface SelectFieldProps {
  id: string;
  label: string;
  error?: string;
  hint?: string;
  registration: UseFormRegisterReturn;
  options: { value: string; label: string }[];
  placeholder: string;
  disabled?: boolean;
}

export function SelectField({ id, label, error, hint, registration, options, placeholder, disabled }: SelectFieldProps) {
  return (
    <FieldShell id={id} label={label} hint={hint} error={error}>
      <select
        id={id}
        disabled={disabled}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy(id, hint, error)}
        className={`field-input max-w-md disabled:bg-nhs-grey-5 disabled:text-nhs-secondary ${error ? 'field-input-error' : ''}`}
        {...registration}
      >
        <option value="">{placeholder}</option>
        {options.map((o) => (
          <option key={o.value} value={o.value}>
            {o.label}
          </option>
        ))}
      </select>
    </FieldShell>
  );
}
