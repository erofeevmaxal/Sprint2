from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[3]
diff = subprocess.check_output(['git', '-c', 'core.quotePath=false', 'diff', '--unified=0', '--no-color'], cwd=root, text=True, encoding='utf-8')
changed = {}
current = None
number = 0
for line in diff.splitlines():
    if line.startswith('+++ b/'):
        current = line[6:]
    elif line.startswith('@@'):
        number = int(re.search(r'\+(\d+)', line).group(1))
    elif line.startswith('+') and current:
        if line[1:] != line[1:].rstrip():
            changed.setdefault(current, set()).add(number)
        number += 1
    elif line.startswith(' '):
        number += 1
for name, numbers in changed.items():
    path = root / name
    lines = path.read_text(encoding='utf-8-sig').splitlines(keepends=True)
    for number in numbers:
        newline = '\n' if lines[number - 1].endswith('\n') else ''
        lines[number - 1] = lines[number - 1].rstrip() + newline
    path.write_text(''.join(lines), encoding='utf-8')
