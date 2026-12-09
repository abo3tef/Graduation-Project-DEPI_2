import {QueryClient, QueryClientProvider} from '@tanstack/react-query';
import {render, screen} from '@testing-library/react';
import {NextIntlClientProvider} from 'next-intl';
import type {ComponentProps, ReactNode} from 'react';
import {describe, expect, it, vi} from 'vitest';
import enMessages from '@/messages/en.json';
import {Footer} from '@/components/layout/Footer';
import {HomeLanding} from './HomeLanding';

vi.mock('@/i18n/navigation', () => ({
  Link: (props: ComponentProps<'a'>) => <a {...props} />,
  usePathname: () => '/'
}));

vi.mock('framer-motion', () => {
  const MotionElement = ({children}: {children?: ReactNode}) => <>{children}</>;

  return {
    motion: {
      article: MotionElement,
      div: MotionElement,
      h1: MotionElement,
      i: MotionElement,
      path: MotionElement,
      p: MotionElement,
      span: MotionElement
    }
  };
});

vi.mock('./testimonials.api', () => ({
  getTestimonials: async () => []
}));

function renderLanding() {
  const queryClient = new QueryClient({
    defaultOptions: {queries: {gcTime: Infinity, retry: false}}
  });

  return render(
    <NextIntlClientProvider locale="en" messages={enMessages}>
      <QueryClientProvider client={queryClient}>
        <HomeLanding />
        <Footer />
      </QueryClientProvider>
    </NextIntlClientProvider>
  );
}

describe('public landing page navigation', () => {
  it('routes both primary calls to action and footer account links to their forms', () => {
    renderLanding();

    expect(
      screen.getAllByRole('link', {name: 'Start your journey'}).map((link) => link.getAttribute('href'))
    ).toEqual(['/register', '/register']);
    expect(screen.getByRole('link', {name: 'Sign in'})).toHaveAttribute('href', '/login');
    expect(screen.getByRole('link', {name: 'Create account'})).toHaveAttribute('href', '/register');
    expect(screen.queryByRole('link', {name: 'Support'})).not.toBeInTheDocument();
  });
});
