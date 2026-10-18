import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';

/**
 * WSL/minimal Linux images often ship Playwright Chromium without
 * libnspr4/libnss3/libasound. Fetch those debs into the user cache (no sudo)
 * and put them on LD_LIBRARY_PATH so chrome-headless-shell can start.
 */
export function applyLinuxLibraries(): void {
  if (process.platform !== 'linux') {
    return;
  }

  const dir = ensureLinuxLibraryDir();
  if (!dir) {
    return;
  }

  process.env.LD_LIBRARY_PATH = [dir, process.env.LD_LIBRARY_PATH]
    .filter(Boolean)
    .join(':');
}

function ensureLinuxLibraryDir(): string | undefined {
  const root = path.join(os.homedir(), '.cache', 'ms-playwright', 'syslibs');
  const existing = findLibDir(root);
  if (existing) {
    return existing;
  }

  try {
    downloadDebs(root);
  } catch {
    return undefined;
  }

  return findLibDir(root);
}

function findLibDir(root: string): string | undefined {
  const triples = ['x86_64-linux-gnu', 'aarch64-linux-gnu'];
  for (const triple of triples) {
    const dir = path.join(root, 'root', 'usr', 'lib', triple);
    if (fs.existsSync(path.join(dir, 'libnspr4.so'))) {
      return dir;
    }
  }
  return undefined;
}

function downloadDebs(root: string): void {
  const debs = path.join(root, 'debs');
  fs.mkdirSync(debs, { recursive: true });

  const packages = ['libnspr4', 'libnss3', 'libasound2t64'];
  try {
    execFileSync('apt-get', ['download', ...packages], {
      cwd: debs,
      stdio: 'pipe',
    });
  } catch {
    execFileSync('apt-get', ['download', 'libnspr4', 'libnss3', 'libasound2'], {
      cwd: debs,
      stdio: 'pipe',
    });
  }

  const extractRoot = path.join(root, 'root');
  for (const name of fs.readdirSync(debs)) {
    if (!name.endsWith('.deb')) {
      continue;
    }
    execFileSync('dpkg-deb', ['-x', path.join(debs, name), extractRoot], {
      stdio: 'pipe',
    });
  }
}
