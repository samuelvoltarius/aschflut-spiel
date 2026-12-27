"""Compile the two passes in memory using Windows D3DCompiler and the installed Unity includes."""
from pathlib import Path
import ctypes as c
from ctypes import wintypes
ROOT=Path(__file__).resolve().parent
CG=Path("C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor/Data/Resources/CGIncludes")
P=c.c_void_p
U=c.c_uint
I=c.c_int
F=c.c_float
Sz=c.c_size_t
ref=c.byref
def call(obj,index,rtype,*params):
    vtable=c.cast(obj,c.POINTER(c.POINTER(P))).contents
    types,values=zip(*params) if params else ((),())
    f=c.WINFUNCTYPE(rtype,P,*types)(vtable[index])
    return f(obj,*values)
def blob(pointer):
    buf=c.string_at(call(pointer,3,P),call(pointer,4,Sz))
    call(pointer,2,U)
    return buf
def compile_source(data,entry,target,path=CG/"UnityCG.cginc"):
    source=data.encode('utf8')
    fn=c.WinDLL("d3dcompiler_47.dll").D3DCompile
    fn.restype=I
    fn.argtypes=(c.c_char_p,Sz,c.c_char_p,P,P,c.c_char_p,c.c_char_p,U,U,P,P)
    output=P()
    errs=P()
    hr=fn(source,len(source),str(path).encode(),None,1,entry.encode(),target.encode(),
          (1<<12)|(1<<15),0,ref(output),ref(errs))
    if errs:
        msg=blob(errs).decode('utf8','replace').strip('\x00').strip()
        if hr:raise RuntimeError(msg)
        print(msg)
    if hr:raise RuntimeError('D3DCompile failed 0x%08x'%(hr & 0xFFFFFFFF))
    return blob(output)
def code(shader):
    raw=(ROOT/(shader+".shader")).read_text('utf8')
    main=raw.split('CGPROGRAM')[1].split('ENDCG')[0]
    main=main.replace('#include "Kaskade.cginc"',(ROOT/'Kaskade.cginc').read_text('utf8'))
    return '\n'.join(line for line in main.splitlines() if not line.strip().startswith('#pragma'))
def check():
    for name in ['Kaskade','KaskadeSpruehen']:
        for shadow in (0,1) if name=='Kaskade' else (0,):
            for entry,target,stage in [('vs','vs_5_0','VERTEX'),('ps','ps_5_0','FRAGMENT')]:
                macros=['SHADER_API_D3D11','UNITY_PASS_FORWARDBASE','DIRECTIONAL',
                        'UNITY_ENABLE_REFLECTION_BUFFERS','UNITY_COLORSPACE_LINEAR','SHADER_STAGE_'+stage]
                if shadow:macros+=['SHADOWS_SCREEN']
                data='#define SHADER_TARGET 45\n#define UNITY_VERSION 600060\n'
                data+=''.join('#define '+m+' 1\n' for m in macros)
                result=compile_source(data+code(name),entry,target)
                print(name,shadow,entry,len(result),'B')
if __name__=='__main__':check()
