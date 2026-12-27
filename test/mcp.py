"""Exercise the same stdio bridge that Claude Desktop uses."""
from subprocess import Popen,PIPE,CREATE_NO_WINDOW
import json,sys,pathlib,time
exe=pathlib.Path(sys.argv[1] if len(sys.argv)>1 else 'test/Shtrih.exe').resolve()
p=Popen([str(exe),'--mcp'],stdin=PIPE,stdout=PIPE,stderr=PIPE,encoding='utf8',creationflags=CREATE_NO_WINDOW)
def send(n,m,params=None):
    line=json.dumps({'jsonrpc':'2.0','id':n,'method':m,'params':params or {}},ensure_ascii=False)
    p.stdin.write(line+'\n');p.stdin.flush()
    reply=p.stdout.readline()
    print('raw',reply[:250],flush=True)
    js=json.loads(reply)
    assert js['id']==n
    return js['result']
try:
    info=send(1,'initialize',dict(protocolVersion='2025-06-18',capabilities={},clientInfo=dict(name='local-test',version='0.1')))
    assert info['serverInfo']['name']=='shtrih'
    tools=send(2,'tools/list')['tools']
    assert tools[0]['name']=='perform' and tools[0]['inputSchema']['properties']['actions']['type']=='array'
    bad=send(3,'tools/call',dict(name='perform',arguments={'actions':[dict(tool='exec')]}))
    assert bad['isError']
    if '--schema' not in sys.argv:
        ok=send(4,'tools/call',dict(name='perform',arguments={'actions':[dict(tool='run',amount=230,dir='left'),dict(tool='jump'),dict(tool='wave')]}))
        assert not ok['isError']
        print('MCP -> motion: PASS',flush=True)
finally:
    p.stdin.close();p.wait(timeout=8)
