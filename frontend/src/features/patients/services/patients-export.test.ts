import {describe, expect, it} from 'vitest';
import type {PatientCsvLabels} from './patients-export';
import {buildPatientsCsv} from './patients-export';
import {makePatient} from '../test/test-utils';

const LABELS: PatientCsvLabels = {
  headers: {
    id: 'Patient ID',
    fullName: 'Name',
    dateOfBirth: 'Date of birth',
    gender: 'Gender',
    phone: 'Phone',
    address: 'Address',
    emergencyContact: 'Emergency contact',
    bloodType: 'Blood type',
    createdAt: 'Added on'
  },
  gender: (value) => value,
  bloodType: (value) => value,
  missingValue: '—'
};

describe('patient CSV export', () => {
  it('creates a localized, sorted CSV with all patient columns and safe cell values', () => {
    const csv = buildPatientsCsv(
      [
        makePatient({id: '2', fullName: 'Zeinab', phone: null}),
        makePatient({id: '1', fullName: '=Amira', bloodType: 'OPositive'})
      ],
      'ar',
      LABELS
    );

    expect(csv.split('\r\n')).toEqual([
      '"Patient ID","Name","Date of birth","Gender","Phone","Address","Emergency contact","Blood type","Added on"',
      '"1","\'=Amira","1990-04-12","Female","01012345601","12 Nile Street","Mother 01111111111","OPositive","2026-11-17T09:00:00+00:00"',
      '"2","Zeinab","1990-04-12","Female","—","12 Nile Street","Mother 01111111111","—","2026-11-17T09:00:00+00:00"'
    ]);
  });
});
