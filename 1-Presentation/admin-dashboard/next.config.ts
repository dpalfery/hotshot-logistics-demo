import type { NextConfig } from "next";

const backendSources = new Set<string>();
const isDevelopment = process.env.NODE_ENV === 'development';

if (isDevelopment) {
  for (const source of ['https://localhost:5001', 'wss://localhost:5001', 'http://localhost:5000', 'ws://localhost:5000']) {
    backendSources.add(source);
  }
}

for (const configured of [process.env.NEXT_PUBLIC_API_BASE_URL, process.env.NEXT_PUBLIC_SIGNALR_URL]) {
  if (!configured || !URL.canParse(configured.trim())) continue;
  const { protocol, host, origin } = new URL(configured.trim());
  if (protocol === 'https:' || (isDevelopment && protocol === 'http:')) {
    backendSources.add(origin);
    backendSources.add(`${protocol === 'https:' ? 'wss:' : 'ws:'}//${host}`);
  }
}

const nextConfig: NextConfig = {
  // `next dev` otherwise writes an untracked AGENTS.md of generic Next.js agent rules into this
  // directory on every run.
  agentRules: false,

  // Production HTTPS enforcement
  async headers() {
    return [
      {
        // Apply security headers to all routes
        source: '/(.*)',
        headers: [
          // HTTPS enforcement
          {
            key: 'Strict-Transport-Security',
            value: 'max-age=31536000; includeSubDomains; preload'
          },
          // Prevent clickjacking
          {
            key: 'X-Frame-Options',
            value: 'DENY'
          },
          // Prevent MIME type sniffing
          {
            key: 'X-Content-Type-Options',
            value: 'nosniff'
          },
          // XSS protection
          {
            key: 'X-XSS-Protection',
            value: '1; mode=block'
          },
          // Referrer policy
          {
            key: 'Referrer-Policy',
            value: 'strict-origin-when-cross-origin'
          },
          // Content Security Policy for Azure AD authentication
          {
            key: 'Content-Security-Policy',
            value: [
              "default-src 'self'",
              "script-src 'self' 'unsafe-inline' 'unsafe-eval' https://*.microsoftonline.com https://*.msecnd.net",
              "style-src 'self' 'unsafe-inline' https://*.microsoftonline.com",
              "img-src 'self' data: https: blob:",
              ["connect-src 'self' https://*.microsoftonline.com https://*.msecnd.net", ...backendSources].join(' '),
              "frame-src 'self' https://*.microsoftonline.com",
              "font-src 'self' data: https://*.microsoftonline.com"
            ].join('; ')
          }
        ]
      }
    ];
  },

  // Redirect HTTP to HTTPS in production
  async redirects() {
    return [
      {
        source: '/.well-known/acme-challenge/:path*',
        destination: '/.well-known/acme-challenge/:path*',
        permanent: false,
      },
      // Redirect HTTP to HTTPS for all other routes
      {
        source: '/(.*)',
        has: [
          {
            type: 'header',
            key: 'x-forwarded-proto',
            value: 'http',
          }
        ],
        destination: 'https://:splat',
        permanent: true,
      }
    ];
  },

  // Production optimizations
  compiler: {
    removeConsole: process.env.NODE_ENV === 'production',
  },

  // Enable experimental features for better security
  experimental: {
    scrollRestoration: true,
  },
};

export default nextConfig;
