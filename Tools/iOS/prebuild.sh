#!/bin/bash
set +x
set -euo pipefail
: "${SOLAR_ASC_APP_ID:?Missing Solar Explorer App Store Connect app ID}"
: "${SOLAR_ASC_KEY_ID:?Missing Apple upload key ID}"
: "${SOLAR_ASC_ISSUER_ID:?Missing Apple issuer ID}"
: "${SOLAR_ASC_PRIVATE_KEY_BASE64:?Missing private Apple upload key}"
# Never echo credentials, even as masking commands. Keep all key material in memory.
ruby -rbase64 -ropenssl -e '
  begin
    raise unless ENV.fetch("SOLAR_ASC_APP_ID").match?(/\A[1-9][0-9]*\z/)
    raise unless ENV.fetch("SOLAR_ASC_KEY_ID").match?(/\A[A-Z0-9]{10}\z/)
    raise unless ENV.fetch("SOLAR_ASC_ISSUER_ID").match?(/\A[0-9a-f-]{36}\z/i)
    key = OpenSSL::PKey.read(Base64.strict_decode64(ENV.fetch("SOLAR_ASC_PRIVATE_KEY_BASE64")))
    raise unless key.is_a?(OpenSSL::PKey::EC) && key.private?
  rescue StandardError
    abort "Apple upload configuration is invalid; check the private Unity build settings."
  end
'
printf '%s\n' 'Apple upload configuration validated; credentials remain outside source control.'
