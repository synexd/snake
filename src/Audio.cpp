// Snake's capture threads own one WASAPI client each. No dependency on drivers
// such as Stereo Mix. Audio never leaves this process except via a private pipe.
#define NOMINMAX
#define WIN32_LEAN_AND_MEAN
#define NTDDI_VERSION 0x0A00000B
#define _WIN32_WINNT 0x0A00
#include <windows.h>
#include <mmdeviceapi.h>
#include <audioclient.h>
#include <audioclientactivationparams.h>
#include <functiondiscoverykeys_devpkey.h>
#include <wrl.h>
#include <algorithm>
#include <memory>
using namespace Microsoft::WRL;
#define API extern "C" __declspec(dllexport)
#define CHECK(call) do { HRESULT h_=(call); if (FAILED(h_)) return h_; } while(0)

API HRESULT Devices(int mic, void (__stdcall *add)(LPCWSTR, LPCWSTR)) {
    ComPtr<IMMDeviceEnumerator> e;
    CHECK(CoCreateInstance(__uuidof(MMDeviceEnumerator),nullptr,CLSCTX_ALL,IID_PPV_ARGS(&e)));
    ComPtr<IMMDeviceCollection> list;
    CHECK(e->EnumAudioEndpoints(mic ? eCapture : eRender,DEVICE_STATE_ACTIVE,&list));
    UINT n=0;
    CHECK(list->GetCount(&n));
    for(UINT i=0;i<n;i++){
        ComPtr<IMMDevice> device;
        ComPtr<IPropertyStore> props;
        LPWSTR id=nullptr;
        PROPVARIANT name{};
        if(SUCCEEDED(list->Item(i,&device)) && SUCCEEDED(device->OpenPropertyStore(STGM_READ,&props)) &&
            SUCCEEDED(device->GetId(&id)) && SUCCEEDED(props->GetValue(PKEY_Device_FriendlyName,&name)) && name.vt==VT_LPWSTR)
            add(id,name.pwszVal);
        CoTaskMemFree(id);
        PropVariantClear(&name);
    }
    return S_OK;
}

class Activation final : public RuntimeClass<RuntimeClassFlags<ClassicCom>,IActivateAudioInterfaceCompletionHandler,FtmBase> {
public:
    HANDLE ready=CreateEventW(nullptr,TRUE,FALSE,nullptr);
    HRESULT result=E_PENDING;
    ComPtr<IAudioClient> client;
    ~Activation(){ if(ready) CloseHandle(ready); }
    STDMETHODIMP ActivateCompleted(IActivateAudioInterfaceAsyncOperation* op) override {
        ComPtr<IUnknown> unknown;
        HRESULT hr=op->GetActivateResult(&result,&unknown);
        if(FAILED(hr)) result=hr;
        else if(SUCCEEDED(result)) result=unknown.As(&client);
        SetEvent(ready);
        return S_OK;
    }
};

struct Input {
    ComPtr<IAudioClient> client;
    ComPtr<IAudioCaptureClient> reader;
    int channels;
    HRESULT Open(bool mic,LPCWSTR id,DWORD pid,bool stereo){
        if(pid) {
            AUDIOCLIENT_ACTIVATION_PARAMS ap{};
            ap.ActivationType=AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK;
            ap.ProcessLoopbackParams.TargetProcessId=pid;
            ap.ProcessLoopbackParams.ProcessLoopbackMode=PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE;
            PROPVARIANT p{};
            p.vt=VT_BLOB; p.blob.cbSize=sizeof(ap); p.blob.pBlobData=reinterpret_cast<BYTE*>(&ap);
            auto handler=Make<Activation>();
            ComPtr<IActivateAudioInterfaceAsyncOperation> op;
            CHECK(ActivateAudioInterfaceAsync(VIRTUAL_AUDIO_DEVICE_PROCESS_LOOPBACK,__uuidof(IAudioClient),&p,handler.Get(),&op));
            if(WaitForSingleObject(handler->ready,4000)!=WAIT_OBJECT_0) return HRESULT_FROM_WIN32(ERROR_TIMEOUT);
            CHECK(handler->result);
            client=handler->client;
        } else {
            ComPtr<IMMDeviceEnumerator> e;
            ComPtr<IMMDevice> d;
            CHECK(CoCreateInstance(__uuidof(MMDeviceEnumerator),nullptr,CLSCTX_ALL,IID_PPV_ARGS(&e)));
            if(id && *id) { CHECK(e->GetDevice(id,&d)); }
            else { CHECK(e->GetDefaultAudioEndpoint(mic ? eCapture : eRender,eConsole,&d)); }
            CHECK(d->Activate(__uuidof(IAudioClient),CLSCTX_ALL,nullptr,(void**)client.GetAddressOf()));
        }
        channels=2;
        if(!pid && !mic && !stereo) {
            WAVEFORMATEX* fmt=nullptr;
            if(SUCCEEDED(client->GetMixFormat(&fmt))){
                if(fmt->nChannels==6 || fmt->nChannels==8) channels=fmt->nChannels;
                CoTaskMemFree(fmt);
            }
        }
        WAVEFORMATEX f{WAVE_FORMAT_PCM,(WORD)channels,48000,(DWORD)(96000*channels),(WORD)(channels*2),16,0};
        DWORD flags=AUDCLNT_STREAMFLAGS_AUTOCONVERTPCM | (mic ? 0 : AUDCLNT_STREAMFLAGS_LOOPBACK);
        CHECK(client->Initialize(AUDCLNT_SHAREMODE_SHARED,flags,2000000,0,&f,nullptr));
        CHECK(client->GetService(IID_PPV_ARGS(&reader)));
        return client->Start();
    }
};
API HRESULT AudioOpen(int mic,LPCWSTR id,DWORD pid,int stereo,Input** output,int* channels) {
    auto stream=std::make_unique<Input>();
    CHECK(stream->Open(mic!=0,id,pid,stereo!=0));
    *channels=stream->channels; *output=stream.release(); return S_OK;
}
// Return one complete packet, including its actual QPC time, in 100 ns units.
API HRESULT AudioRead(Input* s,BYTE* dst,int capacity,int* frames,UINT64* stamp) {
    BYTE* data=nullptr;
    UINT32 count=0;
    DWORD flags=0;
    *frames=0;
    CHECK(s->reader->GetBuffer(&data,&count,&flags,nullptr,stamp));
    if(!count) return S_OK;
    int bytes=(int)count*s->channels*2;
    if(bytes<=capacity) {
        if(flags&AUDCLNT_BUFFERFLAGS_SILENT) ZeroMemory(dst,bytes);
        else CopyMemory(dst,data,bytes);
        *frames=count;
    }
    if(flags&AUDCLNT_BUFFERFLAGS_TIMESTAMP_ERROR) *stamp=0;
    return s->reader->ReleaseBuffer(count);
}
API void AudioClose(Input* s) { if(s){s->client->Stop();delete s;} }


// If the control window exits unexpectedly the recorder cannot keep running.
API HANDLE BindEncoder(HANDLE process) {
    HANDLE job=CreateJobObjectW(nullptr,nullptr);
    if(!job)return nullptr;
    JOBOBJECT_EXTENDED_LIMIT_INFORMATION limits{};
    limits.BasicLimitInformation.LimitFlags=JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
    if(!SetInformationJobObject(job,JobObjectExtendedLimitInformation,&limits,sizeof(limits)) ||
            !AssignProcessToJobObject(job,process)){
        CloseHandle(job);return nullptr;
    }
    return job;
}
