import subprocess, sys
from pathlib import Path

def main():
    jdk, output = Path(sys.argv[1]), Path(sys.argv[2])
    output.mkdir(parents=True, exist_ok=True)
    root = Path(__file__).resolve().parent
    package = root.parent.parent / 'Runtime/Platforms/Android/RiseOnAuth.androidlib/src/main/java/com/riseon/auth'
    sources = [str(p) for p in root.rglob('*.java')] + [str(p) for p in package.glob('*.java')]
    subprocess.run([str(jdk/'bin/javac.exe'), '--release', '11', '-d', str(output)] + sources, check=True, timeout=60)
    subprocess.run([str(jdk/'bin/java.exe'), '-cp', str(output), 'BridgeChecks'], check=True, timeout=30)

if __name__ == '__main__':
    try: main()
    except Exception as error:
        print(error, file=sys.stderr)
        raise SystemExit(1)
