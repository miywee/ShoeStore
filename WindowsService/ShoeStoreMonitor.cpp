#define UNICODE
#define _UNICODE
#include <windows.h>
#include <tlhelp32.h>
#include <fstream>
#include <string>

SERVICE_STATUS status = {};
SERVICE_STATUS_HANDLE statusHandle = nullptr;
HANDLE stopEvent = nullptr;
const wchar_t* serviceName = L"ShoeStoreMonitor";

bool IsStoreRunning()
{
    HANDLE snapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (snapshot == INVALID_HANDLE_VALUE) return false;
    PROCESSENTRY32W entry = {};
    entry.dwSize = sizeof(entry);
    bool found = false;
    if (Process32FirstW(snapshot, &entry))
        do { if (_wcsicmp(entry.szExeFile, L"ShoeStore.exe") == 0) { found = true; break; } }
        while (Process32NextW(snapshot, &entry));
    CloseHandle(snapshot);
    return found;
}
void Log(const char* message)
{
    wchar_t folder[MAX_PATH] = {};
    if (!GetEnvironmentVariableW(L"ProgramData", folder, MAX_PATH)) return;
    std::wstring dir = std::wstring(folder) + L"\\ShoeStore";
    CreateDirectoryW(dir.c_str(), nullptr);
    std::ofstream file((dir + L"\\monitor.log").c_str(), std::ios::app);
    SYSTEMTIME now; GetLocalTime(&now);
    file << now.wYear << "-" << now.wMonth << "-" << now.wDay << " "
         << now.wHour << ":" << now.wMinute << ":" << now.wSecond << " " << message << "\n";
}
void Report(DWORD state, DWORD code = NO_ERROR)
{
    status.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    status.dwCurrentState = state;
    status.dwWin32ExitCode = code;
    status.dwControlsAccepted = state == SERVICE_RUNNING ? SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN : 0;
    SetServiceStatus(statusHandle, &status);
}
void WINAPI Handler(DWORD control)
{
    if (control==SERVICE_CONTROL_STOP || control==SERVICE_CONTROL_SHUTDOWN)
    {
        Report(SERVICE_STOP_PENDING);
        if (stopEvent) SetEvent(stopEvent);
    }
}
void WINAPI ServiceMain(DWORD, LPWSTR*)
{
    statusHandle = RegisterServiceCtrlHandlerW(serviceName, Handler);
    if (!statusHandle) return;
    Report(SERVICE_START_PENDING);
    stopEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
    if (!stopEvent) { Report(SERVICE_STOPPED, GetLastError()); return; }
    Report(SERVICE_RUNNING);
    Log("Service started");
    bool previous = false;
    do
    {
        bool running = IsStoreRunning();
        if (running != previous) { Log(running ? "ShoeStore started" : "ShoeStore stopped"); previous = running; }
    } while (WaitForSingleObject(stopEvent, 2000) == WAIT_TIMEOUT);
    Log("Service stopped");
    CloseHandle(stopEvent); stopEvent = nullptr;
    Report(SERVICE_STOPPED);
}
int wmain()
{
    SERVICE_TABLE_ENTRYW table[] = {{const_cast<LPWSTR>(serviceName), ServiceMain}, {nullptr, nullptr}};
    return StartServiceCtrlDispatcherW(table) ? 0 : (int)GetLastError();
}
