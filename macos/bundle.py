"""Write the native bundle metadata from the shared assembly version and icon."""
from pathlib import Path
import plistlib
import re
import struct
import sys

app = Path(sys.argv[1]) / 'Contents'
source = Path('src/DesktopPets.cs').read_text(encoding='utf-8-sig')
version = re.search(r'AssemblyInformationalVersion\("(\d+\.\d+\.\d+)"\)', source)[1]
info = dict(
    CFBundleExecutable='DesktopPets', CFBundleName='DesktopPets',
    CFBundleIdentifier='io.github.petershor99-qa.DesktopPets',
    CFBundlePackageType='APPL', CFBundleIconFile='DesktopPets.icns',
    CFBundleShortVersionString=version, CFBundleVersion=version,
    LSMinimumSystemVersion='14.0', LSUIElement=True, NSHighResolutionCapable=True,
    NSPrincipalClass='NSApplication', CFBundleDevelopmentRegion='ru',
)
(app / 'Info.plist').write_bytes(plistlib.dumps(info))
ico = Path('assets/DesktopPets.ico').read_bytes()
chunks = []
for i in range(struct.unpack_from('<H', ico, 4)[0]):
    w, h, _, _, _, _, length, offset = struct.unpack_from('<BBBBHHII', ico, 6 + 16*i)
    kind = {16:b'icp4', 32:b'icp5', 128:b'ic07'}.get(w)
    if kind and w == h and ico[offset:offset+4] == b'\x89PNG':
        chunks.append(struct.pack('>4sI', kind, length+8) + ico[offset:offset+length])
assert chunks
content = b''.join(chunks)
(app / 'Resources/DesktopPets.icns').write_bytes(struct.pack('>4sI', b'icns', len(content)+8) + content)
print(version)
