#!/usr/bin/env python3
"""Local JWT generator for testing (dummy data only). Signs HS256 with the JWT_SECRET env var.

Examples:
  python3 make_token.py --role Admin
  python3 make_token.py --role User --expired
  python3 make_token.py --issuer WRONG
  python3 make_token.py --audience WRONG
  python3 make_token.py --bad-signature
"""
import argparse, base64, hmac, hashlib, json, os, sys, time

def b64(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode()

ap = argparse.ArgumentParser()
ap.add_argument("--role", default="User", choices=["User", "Admin"])
ap.add_argument("--user", default="tester")
ap.add_argument("--issuer", default="SCM-4238")
ap.add_argument("--audience", default="SCM-4238-Clients")
ap.add_argument("--expired", action="store_true", help="token expired one hour ago")
ap.add_argument("--bad-signature", action="store_true", help="sign with a different key")
a = ap.parse_args()

secret = os.environ.get("JWT_SECRET")
if not secret:
    sys.exit("Set JWT_SECRET first (same value the services use).")
if a.bad_signature:
    secret = secret + "-tampered"

now = int(time.time())
payload = {
    "unique_name": a.user,
    "role": a.role,
    "iss": a.issuer,
    "aud": a.audience,
    "iat": now,
    "exp": now - 3600 if a.expired else now + 3600,
}
header = {"alg": "HS256", "typ": "JWT"}
signing_input = b64(json.dumps(header, separators=(",", ":")).encode()) + "." + \
                b64(json.dumps(payload, separators=(",", ":")).encode())
sig = hmac.new(secret.encode(), signing_input.encode(), hashlib.sha256).digest()
print(signing_input + "." + b64(sig))
