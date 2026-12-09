import {NextIntlClientProvider} from 'next-intl';
import {fireEvent, render, screen} from '@testing-library/react';
import {describe, expect, it, vi} from 'vitest';
import messages from '@/messages/en.json';
import {AdminUsersTable} from './AdminUsersTable';

const USERS = [
  {
    id: '11111111-1111-4111-8111-111111111111',
    role: 'Doctor' as const,
    fullName: 'Dr One',
    email: 'doctor@medilog.test',
    phone: null,
    specialization: 'General Medicine',
    status: 'Active' as const,
    emailVerified: true,
    createdAtUtc: '2026-11-18T09:00:00+00:00'
  },
  {
    id: '22222222-2222-4222-8222-222222222222',
    role: 'Secretary' as const,
    fullName: 'Secretary One',
    email: 'secretary@medilog.test',
    phone: null,
    specialization: null,
    status: 'Active' as const,
    emailVerified: true,
    createdAtUtc: '2026-11-18T09:00:00+00:00'
  },
  {
    id: '33333333-3333-4333-8333-333333333333',
    role: 'Admin' as const,
    fullName: 'Admin One',
    email: 'admin@medilog.test',
    phone: null,
    specialization: null,
    status: 'Active' as const,
    emailVerified: true,
    createdAtUtc: '2026-11-18T09:00:00+00:00'
  }
];

describe('AdminUsersTable', () => {
  it('offers account deletion only for Doctors and Secretaries', () => {
    const onDelete = vi.fn();

    render(
      <NextIntlClientProvider locale="en" messages={messages}>
        <AdminUsersTable
          users={USERS}
          isLoading={false}
          currentUserId={null}
          onStatus={vi.fn()}
          onRole={vi.fn()}
          onAssign={vi.fn()}
          onDelete={onDelete}
        />
      </NextIntlClientProvider>
    );

    const deleteButtons = screen.getAllByRole('button', {name: 'Delete account'});
    expect(deleteButtons).toHaveLength(2);
    fireEvent.click(deleteButtons[0]!);
    expect(onDelete).toHaveBeenCalledWith(USERS[0]);
  });
});
