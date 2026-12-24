"""게임 파일로 빌드한 DLL과 stubs로 빌드한 DLL이 바이트까지 같은지 확인한다.

    python tools/check_stubs.py

게임이 설치된 PC에서만 돌릴 수 있다. stubs를 고치거나 모드가 쓰는 게임 형식이 늘었을 때 돌린다.
"""
import hashlib
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).parent.parent
PROJECT = next((ROOT / "src").glob("*/Plugin.cs")).parent


def build(stubs):
    for d in (PROJECT / "obj", PROJECT / "bin"):
        shutil.rmtree(d, ignore_errors=True)
    subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release", "-v", "q", "-nologo", f"-p:UseStubs={stubs}"], check=True)
    return hashlib.sha256((PROJECT / f"bin/Release/net472/{PROJECT.name}.dll").read_bytes()).hexdigest()


stub, game = build("true"), build("false")
print("stubs", stub)
print("game ", game)
sys.exit("다릅니다. stubs의 선언이 게임과 어긋납니다." if stub != game else 0)
