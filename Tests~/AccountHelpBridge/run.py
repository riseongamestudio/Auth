import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parent
jdk, output = Path(sys.argv[1]), Path(sys.argv[2])
output.mkdir(parents=True, exist_ok=True)
bridge = root.parent.parent / 'Runtime/Platforms/Android/RiseOnAuth.androidlib/src/main/java/com/riseon/auth/AccountHelpBridge.java'
sources = [str(p) for p in root.rglob('*.java')] + [str(bridge)]
subprocess.run([str(jdk / 'bin/javac.exe'), '--release', '11', '-d', str(output)] + sources, check=True, timeout=60)
subprocess.run([str(jdk / 'bin/java.exe'), '-cp', str(output), 'AccountHelpBridgeChecks'], check=True, timeout=30)
