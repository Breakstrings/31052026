from cryptography.hazmat.primitives.serialization import pkcs12
from cryptography.hazmat.primitives import serialization

with open("../certs/gabim_dev.pfx", "rb") as f:
    pfx_data = f.read()

# Contraseña definida anteriormente
password = b"gabim2026"

private_key, certificate, additional_certificates = pkcs12.load_key_and_certificates(pfx_data, password)

# Guardar Certificado PEM
with open("../certs/cert.pem", "wb") as f:
    f.write(certificate.public_bytes(serialization.Encoding.PEM))

# Guardar Clave Privada PEM
with open("../certs/key.pem", "wb") as f:
    f.write(private_key.private_bytes(
        encoding=serialization.Encoding.PEM,
        format=serialization.PrivateFormat.TraditionalOpenSSL,
        encryption_algorithm=serialization.NoEncryption()
    ))

print("✅ Certificados PEM generados exitosamente.")
