#!/bin/sh
set -e
if [ -f /federation-ca/rootCA.pem ]; then
  cp /federation-ca/rootCA.pem /usr/local/share/ca-certificates/mkcert-federation.crt
  update-ca-certificates
fi
exec dotnet watch run --project backend/PolyBucket.Api/Api.csproj --urls "http://*:11666"