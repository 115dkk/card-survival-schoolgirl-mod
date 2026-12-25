"""게임 복사본에서 모드를 처음부터 끝까지 한 번 돌려 본다.

    python tools/smoke_test.py <복사본을 둘 폴더> [--only-this-mod]

설치된 게임과 세이브는 읽기만 한다. 복사본은 제품 이름을 바꾸므로 세이브 폴더도 따로 생긴다.
기본값은 설치된 다른 모드도 함께 복사해 충돌까지 확인하는 것이다.
"""
import os
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).parent.parent
GAME = pathlib.Path(os.environ.get("GamePath", r"C:\Program Files (x86)\Steam\steamapps\common\Card Survival Tropical Island"))
NAME, TEST = b"Card Survival - Tropical Island", b"Card Survival - Schoolgirl Test"
SAVES = pathlib.Path.home() / "AppData/LocalLow/WinterSpring Games"
DATA = "Card Survival - Tropical Island_Data"


def main():
    copy = pathlib.Path(sys.argv[1])
    alone = "--only-this-mod" in sys.argv
    if not (copy / DATA).exists():
        shutil.copytree(GAME, copy, ignore=shutil.ignore_patterns("*.zip", "plugins", "dumps", "cache", "LogOutput.log"))
    settings = copy / DATA / "globalgamemanagers"
    raw = (GAME / DATA / "globalgamemanagers").read_bytes()
    if len(NAME) != len(TEST) or raw.count(NAME) != 1:
        sys.exit("제품 이름을 바꿀 수 없어 중단합니다. 그대로 실행하면 실제 세이브를 건드립니다.")
    settings.write_bytes(raw.replace(NAME, TEST))
    # 유니티는 Player.log를 둘 폴더를 app.info에서 읽는다.
    info = (GAME / DATA / "app.info").read_bytes()
    (copy / DATA / "app.info").write_bytes(info.replace(NAME, TEST))

    plugins = copy / "BepInEx/plugins"
    shutil.rmtree(plugins, ignore_errors=True)
    if alone:
        plugins.mkdir(parents=True)
    else:
        shutil.copytree(GAME / "BepInEx/plugins", plugins, ignore=shutil.ignore_patterns("*.zip", "Schoolgirl"))
    for project, out in (("src/Schoolgirl", "Schoolgirl"), ("tools/SmokeTest", "SmokeTest")):
        subprocess.run(["dotnet", "build", str(ROOT / project), "-c", "Release", "-v", "q", "-nologo"], check=True)
        shutil.copytree(ROOT / project / "bin/Release/net472", plugins / out)

    saves = SAVES / TEST.decode()
    shutil.rmtree(saves, ignore_errors=True)
    saves.mkdir(parents=True)
    options = SAVES / NAME.decode() / "Options.json"
    if options.exists():
        shutil.copy(options, saves)
    shutil.rmtree(copy / "shots", ignore_errors=True)

    exe = copy / "Card Survival - Tropical Island.exe"
    game = subprocess.Popen([str(exe), "-screen-fullscreen", "0", "-screen-width", "1600", "-screen-height", "900"], cwd=copy)
    try:
        game.wait(900)
    except subprocess.TimeoutExpired:
        game.kill()
        print("SMOKE FAIL: 제한 시간 안에 끝나지 않았습니다.")
    log = (copy / "BepInEx/LogOutput.log").read_text(encoding="utf8", errors="replace").splitlines()
    for line in log:
        if "SMOKE" in line or "Schoolgirl" in line or line.startswith("[Error"):
            print(line[:3000])
    text = "\n".join(log)
    sys.exit(0 if "SMOKE DONE" in text and "SMOKE NG" not in text else 1)


main()
