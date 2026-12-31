// frei0r 1.x source for the lifetime of a capture graph. This produces one
// discarded frame. The game and the GPU video path are never touched here.
// In recent Windows builds a graphicscapture threadpool callback can run
// after FFmpeg releases the last library reference. Retain a reference until
// process shutdown so the callback remains valid while the trailer is written.
#include <windows.h>
#include <mmsystem.h>
#include <cstdint>
#define EXPORT extern "C" __declspec(dllexport)
struct Info {const char* name;const char* author; int type,color,abi,major,minor,params; const char* description;};
EXPORT int f0r_init(){
    HMODULE module=LoadLibraryExW(L"GraphicsCapture.dll",nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
    if(!module)return -1;
    timeBeginPeriod(1);
    return 1;
}
EXPORT void f0r_deinit(){timeEndPeriod(1);}
EXPORT void f0r_get_plugin_info(Info* i){*i={"SnakeClock","Snake",1,0,1,1,0,0,"Windows capture timer and session lifetime"};}
EXPORT void f0r_get_param_info(void*,int){}
EXPORT void f0r_get_param_value(void*,void*,int){}
EXPORT void f0r_set_param_value(void*,void*,int){}
EXPORT void* f0r_construct(unsigned w,unsigned h){
    return new size_t(size_t(w)*h);
}
EXPORT void f0r_destruct(void* p){delete static_cast<size_t*>(p);}
EXPORT void f0r_update(void* p,double,const uint32_t*,uint32_t* out){ZeroMemory(out,4* *static_cast<size_t*>(p));}


