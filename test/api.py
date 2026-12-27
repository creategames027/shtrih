import sys,json,threading,subprocess
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
seen=[]
plan={'actions':[dict(tool='run',amount=250,dir='left'),dict(tool='jump'),dict(tool='wave')]}
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*a):pass
    def send(self,d):
        data=json.dumps(d,ensure_ascii=False).encode()
        self.send_response(200)
        self.send_header('Content-Type','application/json; charset=utf-8')
        self.send_header('Content-Length',str(len(data)));self.end_headers();self.wfile.write(data)
    def do_GET(self):
        assert self.path.endswith('/models')
        self.send({'data':[{'id':'mock-code'}]})
    def do_POST(self):
        req=json.loads(self.rfile.read(int(self.headers['content-length'])))
        assert req['model']=='mock-code'
        assert 'Пробеги' in req['messages'][-1]['content']
        if self.path=='/v1/messages':
            assert self.headers['anthropic-version']=='2023-06-01'
            if req.get('tools'):
                assert req['tools'][0]['input_schema']['required']==['actions']
                self.send(dict(content=[dict(type='tool_use',name='perform',input=plan)]))
            else:
                self.send(dict(content=[dict(type='text',text=json.dumps(plan))]))
        else:
            assert self.path=='/v1/chat/completions'
            if req.get('tools'):
                assert req['tools'][0]['function']['name']=='perform'
                msg=dict(role='assistant',tool_calls=[dict(type='function',function=dict(name='perform',arguments=json.dumps(plan)))])
            else: msg=dict(role='assistant',content="<think>test</think>\n"+json.dumps(plan))
            self.send(dict(choices=[dict(message=msg)]))
        seen.append((self.path,bool(req.get('tools'))))
with ThreadingHTTPServer(('127.0.0.1',0),Handler) as server:
    threading.Thread(target=server.serve_forever,daemon=True).start()
    try:
        for mode in ('simple','native'):
            for p in ('anthropic','openai','lm','ollama','custom','gemini','router'):
                r=subprocess.run(['test\\Probe.exe',p,'mock-code',mode,'http://127.0.0.1:%s/v1'%server.server_port],capture_output=True,timeout=12)
                if r.returncode: print(r.stdout.decode(errors='replace'));sys.exit(r.returncode)
                print('pass',p,mode)
        assert len(seen)==14,seen
    finally:server.shutdown()
