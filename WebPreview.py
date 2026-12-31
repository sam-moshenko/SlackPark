from pathlib import Path
import sys, subprocess, shutil, http.server, functools, webbrowser
root=Path(__file__).resolve().parent
cache=root/'work'/'BrowserBuild'
site=cache/'Web'
def patch_touch(folder):
    # Unity 6000.7 JSPI wraps main, but Emscripten dispatches touch directly
    # into the wasm table. A suspending import then throws in iOS WebKit.
    path=folder/'Build'/'Web.framework.js'
    js=path.read_text(encoding='utf-8')
    marker='var touchEventHandlerFunc=e=>{'
    call='if(getWasmTableEntry(callbackfunc)(eventTypeId,touchEvent,userData))e.preventDefault()'
    if 'slackTouchAsync' in js or 'WebAssembly.Suspending' not in js:
        return
    if js.count(marker)!=1 or js.count(call)!=1:
        raise RuntimeError('Unity touch handler changed. Check JSPI before packaging.')
    # Preserve synchronous cancellation for the game canvas only. Do not
    # swallow promise rejections or block clicks on the HTML launch button.
    js=js.replace(marker,'var slackTouchAsync=callbackfunc&&typeof WebAssembly.promising==="function"?WebAssembly.promising(wasmTable.get(callbackfunc)):null;'+marker)
    js=js.replace(call,'if(slackTouchAsync){if(e.cancelable&&e.target===Module["canvas"])e.preventDefault();slackTouchAsync(eventTypeId,touchEvent,userData)}else '+call)
    tmp=path.with_suffix('.js.tmp')
    tmp.write_bytes(js.encode('utf-8'))
    tmp.replace(path)

def mobile_web(folder):
    for name in ('mobile.css','mobile.js','voice.js','recorder.js'):
        shutil.copyfile(root/'Assets/WebGLTemplates/SlackPark'/name,folder/name)
    path=folder/'Build'/'Web.framework.js'
    js=path.read_text(encoding='utf-8')
    if 'window.ParkTouch.audio(' in js:
        return
    def replace(old,new):
        nonlocal js
        if js.count(old)!=1:
            raise RuntimeError('Check Unity WebGL mobile bridge: '+old)
        js=js.replace(old,new)
    # Use the actual Unity context so iOS can resume it inside a user gesture.
    replace('WEBAudio.audioContext=new AudioContext;', 'WEBAudio.audioContext=new AudioContext;WEBAudio.parkOutput=window.ParkTouch.audio(WEBAudio.audioContext);')
    replace('this.gain.connect(WEBAudio.audioContext.destination)', 'this.gain.connect(WEBAudio.parkOutput)')
    # Keep fingers holding virtual buttons out of the camera touch list.
    for field in ('touches','changedTouches','targetTouches'):
        prefix='var touchEventHandlerFunc=e=>{'
        begin=js.index(prefix)
        end=js.index('var touchEvent=',begin)
        part=js[begin:end]
        replace(part,part.replace('e.'+field,'window.ParkTouch.world(e.'+field+')'))
    for data in ('keyEventData','wheelEvent'):
        call=f'getWasmTableEntry(callbackfunc)(eventTypeId,{data},userData)'
        replace(call, f'(e.slackPad&&typeof WebAssembly.promising==="function"?WebAssembly.promising(wasmTable.get(callbackfunc))(eventTypeId,{data},userData):{call})')
    tmp=path.with_suffix('.js.tmp')
    tmp.write_bytes(js.encode('utf-8'))
    tmp.replace(path)

def package_itch(folder, destination):
    from zipfile import ZipFile, ZIP_DEFLATED
    files=sorted(x for x in folder.rglob('*') if x.is_file())
    if len(files)>1000 or sum(x.stat().st_size for x in files)>500000000:
        raise ValueError("itch.io total size limit exceeded")
    tmp=destination.with_suffix('.zip.tmp')
    with ZipFile(tmp,'w',ZIP_DEFLATED,compresslevel=5) as z:
        for x in files:
            name=x.relative_to(folder).as_posix()
            if x.stat().st_size>200000000 or len(name)>240 or x.is_symlink() or not x.resolve().is_relative_to(folder.resolve()):
                raise ValueError(name)
            z.write(x,name)
    with ZipFile(tmp) as z:
        for name in ('index.html','Build/Web.wasm','Build/Web.data','Build/Web.loader.js','Build/Web.framework.js','StreamingAssets/Inter-LICENSE.txt'):
            if not z.getinfo(name).file_size: raise ValueError(name)
        if z.testzip(): raise ValueError("ZIP checksum failure")
    tmp.replace(destination)
    print("Ready for itch.io:",destination,flush=True)

if sys.argv[1]=='build':
    cache.mkdir(exist_ok=True,parents=True)
    for folder in ['Assets','Packages','ProjectSettings']:
        shutil.copytree(root/folder,cache/folder,dirs_exist_ok=True)
    exe=Path('C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe')
    process=subprocess.Popen([str(exe),'-batchmode','-nographics','-quit','-projectPath',str(cache),'-buildTarget','WebGL','-executeMethod','ParkBuild.BuildWeb','-logFile',str(cache.parent/'BrowserBuild.log')])
    import time
    started=time.monotonic()
    print('Unity is starting. First WebGL build can take 10+ minutes.',flush=True)
    while True:
        try:
            rc=process.wait(timeout=15)
            break
        except subprocess.TimeoutExpired:
            bee=cache/'Library'/'Bee'
            objects=sum(1 for _ in (bee/'artifacts'/'WebGL').rglob('*.o'))
            minutes,seconds=divmod(int(time.monotonic()-started),60)
            print(f'{minutes:02}:{seconds:02} Unity running | {objects} cached objects | details in work/BrowserBuild.log',flush=True)
    if rc: sys.exit(rc)
    assert (site/'index.html').is_file() and list((site/'Build').glob('*.wasm'))
    patch_touch(site)
    mobile_web(site)
    package_itch(site,root/'SlackPark-itch.zip')
    sys.exit(0)
if sys.argv[1] in ('serve','lan'):
    import urllib.request, socket, ipaddress, threading
    if not (site/'index.html').is_file():
        sys.exit('Run BuildWeb.cmd first.')
    port=8176
    class Handler(http.server.SimpleHTTPRequestHandler):
        extensions_map={**http.server.SimpleHTTPRequestHandler.extensions_map,'.wasm':'application/wasm','.data':'application/octet-stream','.js':'application/javascript'}
        def list_directory(self,path):
            self.send_error(403)
        def translate_path(self,path):
            target=Path(super().translate_path(path)).resolve()
            if not target.is_relative_to(site.resolve()):
                return str(site/'not-found')
            return str(target)
        def end_headers(self):
            self.send_header("Cache-Control","no-cache")
            super().end_headers()

    class LocalServer(http.server.ThreadingHTTPServer):
        def verify_request(self,request,address):
            return ipaddress.ip_address(address[0]) in self.network

    def listen(host, prefix):
        url=f'http://{host}:{port}/'
        try:
            server=LocalServer((host,port),functools.partial(Handler,directory=str(site)))
        except OSError:
            opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
            with opener.open(url,timeout=2) as response:
                if response.read()!=(site/'index.html').read_bytes():
                    sys.exit(f'{url} is already in use')
            print('Already running:',url,flush=True)
            return None
        server.network=ipaddress.ip_network(f'{host}/{prefix}',strict=False)
        print('SlackPark',url,'- keep this window open',flush=True)
        return server

    # Listen only on the home Wi-Fi subnet, never on VPN or public interfaces.
    wifi=next((a for a in socket.gethostbyname_ex(socket.gethostname())[2] if a.startswith('192.168.0.')),None)
    servers=[]
    if wifi:
        servers.append(listen(wifi,24))
    elif sys.argv[1]=='lan':
        sys.exit('No address on 192.168.0.0/24. Check Wi-Fi.')
    if sys.argv[1]=='serve':
        servers.append(listen('127.0.0.1',32))
    running=[s for s in servers if s is not None]
    for server in running:
        threading.Thread(target=server.serve_forever,daemon=True).start()
    if sys.argv[1]=='serve':
        webbrowser.open(f'http://127.0.0.1:{port}/')
    if running:
        try:
            threading.Event().wait()
        except KeyboardInterrupt:
            for server in running:
                server.shutdown()
                server.server_close()
