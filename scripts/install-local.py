#!/usr/bin/env python3
"""Instala o protótipo no XIVLauncher Linux, com backup e sem o jogo aberto."""
import datetime
import json
import os
from pathlib import Path
import shutil
import sys
import tempfile


def main():
    # Read process names only, never command lines containing login tickets.
    for process in Path('/proc').iterdir():
        if not process.name.isdigit():
            continue
        try:
            name = (process / 'comm').read_text().strip().lower()
        except (OSError, UnicodeError):
            continue
        if name.startswith('ffxiv_dx11') or name in ('ffxiv.exe', 'dalamud.injecto'):
            sys.exit('Feche o FFXIV antes de instalar, para evitar que ele sobrescreva a configuração.')

    root = Path(__file__).resolve().parent.parent
    output = root / 'FFXIVSocial' / 'bin' / 'Release'
    files = ['FFXIVSocial.dll', 'FFXIVSocial.json', 'FFXIVSocial.deps.json']
    if any(not (output / name).is_file() for name in files):
        sys.exit('Compile primeiro com: bash scripts/build.sh')
    manifest = json.loads((output / 'FFXIVSocial.json').read_text())
    if manifest.get('DalamudApiLevel') != 15:
        sys.exit('O pacote precisa ser para Dalamud API 15.')

    launcher = Path.home() / '.xlcore'
    config_path = launcher / 'dalamudConfig.json'
    if not config_path.is_file():
        sys.exit('Não encontrei ~/.xlcore/dalamudConfig.json. Use o registro manual descrito no README.')
    original = config_path.read_bytes()
    config = json.loads(original.decode('utf-8-sig'))
    destination = launcher / 'devPlugins' / 'FFXIVSocial'
    wine_path = 'Z:' + str(destination / 'FFXIVSocial.dll').replace('/', '\\')
    locations = config.get('DevPluginLoadLocations', [])
    entries = locations.get('$values', []) if isinstance(locations, dict) else locations
    if not isinstance(entries, list):
        sys.exit('Formato de DevPluginLoadLocations inesperado; nenhuma alteração foi feita.')
    entry = next((item for item in entries if item.get('Path', '').lower() == wine_path.lower()), None)
    if entry is None:
        entries.append({
            '$type': 'Dalamud.Configuration.DevPluginLocationSettings, Dalamud',
            'Path': wine_path,
            'IsEnabled': True,
            'Nickname': 'FFXIV Social',
        })
    else:
        entry['IsEnabled'] = True
    if isinstance(locations, dict):
        locations['$values'] = entries
    else:
        locations = entries
    config['DevPluginLoadLocations'] = locations
    config['DevMode'] = True

    stamp = datetime.datetime.now().strftime('%Y%m%d-%H%M%S-%f')
    backup_dir = launcher / 'backups' / f'ffxivsocial-{stamp}'
    backup_dir.mkdir(parents=True)
    (backup_dir / 'dalamudConfig.json').write_bytes(original)
    if destination.exists():
        shutil.copytree(destination, backup_dir / 'previous-plugin')
    destination.mkdir(parents=True, exist_ok=True)
    for name in files:
        shutil.copy2(output / name, destination / name)

    encoded = (json.dumps(config, ensure_ascii=False, indent=2) + '\n').encode('utf-8')
    temporary = None
    try:
        with tempfile.NamedTemporaryFile(dir=config_path.parent, delete=False) as handle:
            temporary = Path(handle.name)
            handle.write(encoded)
            handle.flush()
            os.fsync(handle.fileno())
        temporary.chmod(config_path.stat().st_mode & 0o777)
        # Avoid silently overwriting an intervening write from a launcher/session.
        if config_path.read_bytes() != original:
            sys.exit(f'A configuração mudou durante a instalação; registro cancelado. Backup: {backup_dir}')
        temporary.replace(config_path)
    finally:
        if temporary is not None:
            temporary.unlink(missing_ok=True)
    print(f'Plugin copiado: {destination}')
    print(f'Backup: {backup_dir}')
    print('Abra /xlplugins e habilite FFXIV Social em Dev Plugins, se necessário.')
    print('Teste sem enviar ao grupo: /social preview hey')


if __name__ == '__main__':
    main()
