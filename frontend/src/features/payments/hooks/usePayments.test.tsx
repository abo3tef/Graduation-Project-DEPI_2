import {renderHook, waitFor} from '@testing-library/react';
import {QueryClient, QueryClientProvider} from '@tanstack/react-query';
import type {PropsWithChildren} from 'react';
import {describe, expect, it, vi} from 'vitest';
import type {PagedResult} from '@/types/paging';
import type {Payment, PaymentFilters} from '../types/payment.types';
import {listPayments} from '../services/payments.service';
import {usePayments} from './usePayments';

vi.mock('../services/payments.service', () => ({
  createPayment: vi.fn(),
  isPaymentPartiallyRecordedError: vi.fn(),
  isStripeCheckoutPartiallyCreatedError: vi.fn(),
  createStripeCheckoutSession: vi.fn(),
  listPayableAppointments: vi.fn(),
  listPayments: vi.fn(),
  updatePaymentStatus: vi.fn()
}));

const FILTERS: PaymentFilters = {
  status: 'all',
  method: 'all',
  page: 1,
  pageSize: 10
};

const PENDING_STRIPE_PAYMENT: Payment = {
  id: 'payment-1',
  patientId: 'patient-1',
  patientName: 'Test Patient',
  doctorId: 'doctor-1',
  appointmentId: 'appointment-1',
  appointmentDate: '2026-11-12',
  amount: 250,
  method: 'stripe',
  status: 'pending',
  paidAt: null,
  notes: null,
  stripeCheckoutState: 'open',
  stripeCheckoutExpiresAt: null
};

const PAID_STRIPE_PAGE: PagedResult<Payment> = {
  items: [{...PENDING_STRIPE_PAYMENT, status: 'paid'}],
  page: 1,
  pageSize: 10,
  totalCount: 1,
  totalPages: 1
};

function paymentPage(payment: Payment): PagedResult<Payment> {
  return {
    items: [payment],
    page: 1,
    pageSize: 10,
    totalCount: 1,
    totalPages: 1
  };
}

describe('usePayments', () => {
  it('refreshes a Stripe payment while it is pending', async () => {
    vi.mocked(listPayments).mockResolvedValue(paymentPage(PENDING_STRIPE_PAYMENT));

    const queryClient = new QueryClient({
      defaultOptions: {queries: {retry: false, gcTime: Infinity}}
    });
    const wrapper = ({children}: PropsWithChildren) => (
      <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    );
    const {result, unmount} = renderHook(() => usePayments(FILTERS), {wrapper});

    await waitFor(() => {
      expect(result.current.data?.items[0]?.status).toBe('pending');
    });
    expect(listPayments).toHaveBeenCalled();
    expect(result.current.error).toBeNull();
    expect(listPayments).toHaveBeenCalledTimes(1);
    vi.mocked(listPayments).mockClear();
    vi.mocked(listPayments).mockResolvedValue(PAID_STRIPE_PAGE);

    await waitFor(
      () => expect(result.current.data?.items[0]?.status).toBe('paid'),
      {timeout: 6_500}
    );
    expect(listPayments).toHaveBeenCalledTimes(1);

    await new Promise((resolve) => setTimeout(resolve, 5_100));
    expect(listPayments).toHaveBeenCalledTimes(1);

    unmount();
    queryClient.clear();
  }, 13_000);
});
