"""
Zero-dependency pure-Python P-256 VAPID keypair generator for Cloudflare Worker Web Push.
Outputs VAPID_PUBLIC_KEY (65-byte uncompressed base64url) & VAPID_PRIVATE_KEY (32-byte scalar base64url).
"""
import base64
import secrets

# NIST P-256 curve parameters
P = 0xFFFFFFFF00000001000000000000000000000000FFFFFFFFFFFFFFFFFFFFFFFF
A = P - 3
N = 0xFFFFFFFF00000000FFFFFFFFFFFFFFFFBCE6FAADA7179E84F3B9CAC2FC632551
Gx = 0x6B17D1F2E12C4247F8BCE6E563A440F277037D812DEB33A0F4A13945D898C296
Gy = 0x4FE342E2FE1A7F9B8EE7EB4A7C0F9E162BCE33576B315ECECBB6406837BF51F5


def pt_add(p1, p2):
    if p1 is None:
        return p2
    if p2 is None:
        return p1
    x1, y1 = p1
    x2, y2 = p2
    if x1 == x2:
        if (y1 + y2) % P == 0:
            return None
        lam = (3 * x1 * x1 + A) * pow(2 * y1, P - 2, P) % P
    else:
        lam = (y2 - y1) * pow(x2 - x1, P - 2, P) % P
    x3 = (lam * lam - x1 - x2) % P
    y3 = (lam * (x1 - x3) - y1) % P
    return (x3, y3)


def scalar_mul(k, pt):
    res = None
    addend = pt
    while k:
        if k & 1:
            res = pt_add(res, addend)
        addend = pt_add(addend, addend)
        k >>= 1
    return res


def b64u(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def main():
    d = secrets.randbelow(N - 1) + 1
    x, y = scalar_mul(d, (Gx, Gy))
    pub_raw = b"\x04" + x.to_bytes(32, "big") + y.to_bytes(32, "big")
    priv_raw = d.to_bytes(32, "big")
    print("=== Copy these two keys into Cloudflare Worker Secrets ===")
    print("VAPID_PUBLIC_KEY =", b64u(pub_raw))
    print("VAPID_PRIVATE_KEY =", b64u(priv_raw))


if __name__ == "__main__":
    main()
