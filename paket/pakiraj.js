// Builds the game people can run without installing anything: dist/Tulumator (Tulumator.exe and what it needs) and
// dist/Tulumator.zip. Run from the project root with "npm run package". Windows only.
const fs = require('fs');
const { execSync } = require('child_process');
const run = cmd => execSync(cmd, { stdio: 'inherit' });
const out = 'dist/Tulumator';

run('npm run build');
fs.rmSync(out, { recursive: true, force: true });
run(`dotnet publish server -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:AssemblyName=Tulumator -p:DebugType=none -o ${out}`);
for (const iis of ['web.config', 'aspnetcorev2_inprocess.dll']) fs.rmSync(`${out}/${iis}`, { force: true }); // only for IIS
fs.cpSync('content', `${out}/content`, { recursive: true });
fs.copyFileSync('paket/PROCITAJ.txt', `${out}/PROCITAJ.txt`);
// cloudflared (Cloudflare, Apache 2.0) gives the game its internet address. Downloaded once; delete dist/cloudflared.exe for a newer one.
if (!fs.existsSync('dist/cloudflared.exe')) run('curl -fL -o dist/cloudflared.exe https://github.com/cloudflare/cloudflared/releases/latest/download/cloudflared-windows-amd64.exe');
fs.copyFileSync('dist/cloudflared.exe', `${out}/cloudflared.exe`);
// Everything lives beside the exe, the game listens on the whole network and opens the TV screen by itself.
const settings = JSON.parse(fs.readFileSync(`${out}/appsettings.json`, 'utf8'));
Object.assign(settings, { ContentPath: 'content', HallPath: 'data/hall.json', UsedPath: 'data/used.json', SettingsPath: 'data/settings.json', RoomsPath: 'data/rooms.json', OwnPath: 'data/own', Urls: 'http://0.0.0.0:5000', Tunnel: 'cloudflared.exe', OpenBrowser: true, DevMode: true }) // DevMode: the "+ Bot" button;
fs.writeFileSync(`${out}/appsettings.json`, JSON.stringify(settings, null, 2));
fs.rmSync('dist/Tulumator.zip', { force: true });
run(`powershell -NoProfile -Command "Compress-Archive -Path '${out}' -DestinationPath 'dist/Tulumator.zip'"`);
console.log('\nGotovo: dist/Tulumator/Tulumator.exe i dist/Tulumator.zip');
