// A changing Direct3D swap chain for timing tests, with a readable QPC barcode.
// Render only our own scene. No games, audio playback, or screenshots required.
#include <windows.h>
#include <d3d11_1.h>
#include <wrl.h>
#include <cstdio>
#include <cstdlib>
using Microsoft::WRL::ComPtr;
#define OK(expr) if(FAILED(expr))return 1
int WINAPI WinMain(HINSTANCE, HINSTANCE,LPSTR args,int){
    SetProcessDPIAware();
    int seconds=atoi(args);
    WNDCLASSW wc{};wc.lpfnWndProc=DefWindowProcW;wc.hInstance=GetModuleHandleW(nullptr);wc.lpszClassName=L"SnakeFrameTest";RegisterClassW(&wc);
    RECT area{0,0,1280,720};AdjustWindowRect(&area,WS_OVERLAPPEDWINDOW,FALSE);
    auto win=CreateWindowExW(0,wc.lpszClassName,L"Snake Direct3D timing test",WS_OVERLAPPEDWINDOW,40,50,area.right-area.left,area.bottom-area.top,nullptr,nullptr,nullptr,nullptr);
    if(!win)return 2;
    DXGI_SWAP_CHAIN_DESC d{};
    d.BufferCount=2;d.BufferDesc.Width=1280;d.BufferDesc.Height=720;d.BufferDesc.Format=DXGI_FORMAT_B8G8R8A8_UNORM;
    d.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT; d.OutputWindow=win;d.SampleDesc.Count=1;d.Windowed=TRUE;
    d.SwapEffect=DXGI_SWAP_EFFECT_FLIP_DISCARD;
    ComPtr<ID3D11Device> dev; ComPtr<ID3D11DeviceContext> base;ComPtr<IDXGISwapChain> chain;
    OK(D3D11CreateDeviceAndSwapChain(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,0,nullptr,0,D3D11_SDK_VERSION,&d,&chain,&dev,nullptr,&base));
    ComPtr<ID3D11DeviceContext1> ctx; OK(base.As(&ctx));
    ComPtr<ID3D11Texture2D> tex;OK(chain->GetBuffer(0,IID_PPV_ARGS(&tex)));
    ComPtr<ID3D11RenderTargetView> view;OK(dev->CreateRenderTargetView(tex.Get(),nullptr,&view));
    LARGE_INTEGER f; QueryPerformanceFrequency(&f);
    auto time=[&](){LARGE_INTEGER t;QueryPerformanceCounter(&t);return t.QuadPart*1000/f.QuadPart;};
    auto start=time();int total=0;
    ShowWindow(win,SW_SHOWNOACTIVATE);ShowWindow(win,SW_SHOWNOACTIVATE);
    FILE *file=fopen("build/motion.id","w");fprintf(file,"%lld",(long long)win);fclose(file);
    FILE *log=fopen("build/presents.txt","w");
    while(IsWindow(win) && time()-start<1000LL*seconds){
        MSG m;while(PeekMessage(&m,nullptr,0,0,PM_REMOVE)){TranslateMessage(&m);DispatchMessage(&m);}
        long long ms=time();
        float bg[]={0.04f,0.08f,0.09f,1},green[]={0.17f,0.8f,0.25f,1},white[]={1,1,1,1},black[]={0,0,0,1};
        ctx->ClearRenderTargetView(view.Get(),bg);
        RECT rects[28];int n=0;
        for(int i=0;i<28;i++){
            int x=((ms-start)*(3+i)/20+i*55)%1200;
            rects[n++]={x,120+i*21,x+65,136+i*21};
        }
        ctx->ClearView(view.Get(),green,rects,n);
        RECT r{16,62,16+24*24,86};ctx->ClearView(view.Get(),black,&r,1);
        n=0;for(int b=0;b<24;b++)if(ms&(1<<b))rects[n++]={16+b*24,62,40+b*24,86};
        if(n)ctx->ClearView(view.Get(),white,rects,n);
        OK(chain->Present(1,0));total++;fprintf(log,"%lld\n",ms);
    }
    fclose(log);file=fopen("build/motion.fps","w");fprintf(file,"%.2f",total*1000./(time()-start));fclose(file);
    DestroyWindow(win);return 0;
}


