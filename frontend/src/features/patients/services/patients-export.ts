import type {BloodType, Gender, Patient} from '../types/patient.types';

export type PatientCsvLabels = {
  headers: {
    id: string;
    fullName: string;
    dateOfBirth: string;
    gender: string;
    phone: string;
    address: string;
    emergencyContact: string;
    bloodType: string;
    createdAt: string;
  };
  gender: (value: Gender) => string;
  bloodType: (value: BloodType) => string;
  missingValue: string;
};

export function buildPatientsCsv(
  patients: readonly Patient[],
  locale: string,
  labels: PatientCsvLabels
): string {
  const headers = [
    labels.headers.id,
    labels.headers.fullName,
    labels.headers.dateOfBirth,
    labels.headers.gender,
    labels.headers.phone,
    labels.headers.address,
    labels.headers.emergencyContact,
    labels.headers.bloodType,
    labels.headers.createdAt
  ];

  const sortedPatients = [...patients].sort(
    (left, right) =>
      left.fullName.localeCompare(right.fullName, locale, {sensitivity: 'base'}) ||
      left.id.localeCompare(right.id)
  );

  const rows = sortedPatients.map((patient) => [
    patient.id,
    patient.fullName,
    patient.dateOfBirth,
    labels.gender(patient.gender),
    patient.phone ?? labels.missingValue,
    patient.address ?? labels.missingValue,
    patient.emergencyContact ?? labels.missingValue,
    patient.bloodType ? labels.bloodType(patient.bloodType) : labels.missingValue,
    patient.createdAt
  ]);

  return [headers, ...rows].map((row) => row.map(csvCell).join(',')).join('\r\n');
}

export function downloadPatientsCsv(
  patients: readonly Patient[],
  locale: string,
  labels: PatientCsvLabels
): void {
  const csv = buildPatientsCsv(patients, locale, labels);
  const blob = new Blob([`\uFEFF${csv}`], {type: 'text/csv;charset=utf-8'});
  const url = URL.createObjectURL(blob);
  const anchor = document.createElement('a');
  anchor.href = url;
  anchor.download = `medilog-patients-${new Date().toISOString().slice(0, 10)}.csv`;
  anchor.click();
  URL.revokeObjectURL(url);
}

function csvCell(value: string): string {
  const normalized = value.replace(/\r\n?/g, '\n');
  const safe = /^[\u0000-\u0020]*[=+\-@]/.test(normalized) ? `'${normalized}` : normalized;

  return `"${safe.replaceAll('"', '""')}"`;
}
