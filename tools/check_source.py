"""Run the source policy with the compiler shipped in Unity, without installing an SDK."""
import argparse
from pathlib import Path
import shutil
import struct
import subprocess
import sys


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--unity-data', type=Path, required=True)
    parser.add_argument('--workdir', type=Path, required=True)
    parser.add_argument('--ref')
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    output = args.workdir.resolve()
    if output == root or root in output.parents:
        parser.error('Use an output directory outside the repository.')
    output.mkdir(parents=True, exist_ok=True)
    runtime = args.unity_data / 'DotNetSdk'
    sdk, = (runtime / 'sdk').iterdir()
    compiler = sdk / 'Roslyn/bincore'
    dotnet = runtime / ('dotnet.exe' if sys.platform == 'win32' else 'dotnet')
    framework, = (runtime / 'shared/Microsoft.NETCore.App').iterdir()

    def managed(path):
        data = path.read_bytes()
        pe = struct.unpack_from('<I', data, 0x3c)[0]
        magic = struct.unpack_from('<H', data, pe + 24)[0]
        return magic in (0x10b, 0x20b) and struct.unpack_from('<I', data, pe + 24 + (112 if magic == 0x20b else 96) + 112)[0] != 0

    references = [path for path in framework.glob('*.dll') if managed(path)]
    references += [compiler / name for name in ('Microsoft.CodeAnalysis.dll', 'Microsoft.CodeAnalysis.CSharp.dll')]
    command = [dotnet, compiler / 'csc.dll', '-nologo', '-noconfig', '-nostdlib', '-target:exe',
               '-out:' + str(output / 'SourcePolicy.dll')]
    command += ['-reference:' + str(path) for path in references]
    command += [root / 'tools/SourcePolicy/Program.cs']
    subprocess.run(list(map(str, command)), check=True, timeout=60)
    for name in ('Microsoft.CodeAnalysis.dll', 'Microsoft.CodeAnalysis.CSharp.dll'):
        shutil.copyfile(compiler / name, output / name)
    shutil.copyfile(compiler / 'csc.runtimeconfig.json', output / 'SourcePolicy.runtimeconfig.json')
    run = [str(dotnet), str(output / 'SourcePolicy.dll')]
    subprocess.run([*run, '--self-test'], check=True, timeout=60)
    return subprocess.run([*run, str(root), '--ref' if args.ref else '--worktree', args.ref or '-'], timeout=60).returncode


if __name__ == '__main__':
    try:
        sys.exit(main())
    except subprocess.CalledProcessError as error:
        print(f'Command failed with exit {error.returncode}.', file=sys.stderr)
        sys.exit(2)
    except Exception as error:
        print(error, file=sys.stderr)
        sys.exit(2)
