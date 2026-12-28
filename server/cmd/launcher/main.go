//go:build windows

package main

import (
	"encoding/json"
	"fmt"
	"net/http"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"syscall"
	"time"
	"unsafe"
)

const (
	createNoWindow = 0x08000000
	mbIconError    = 0x00000010
)

var (
	variant     string // optional side-by-side Windows build suffix
	localTest   string // enabled at build time only for the isolated playtest launcher
	healthURL   = "http://127.0.0.1:8080/api/health"
	user32      = syscall.NewLazyDLL("user32.dll")
	messageBoxW = user32.NewProc("MessageBoxW")
)

func showError(title, msg string) {
	t, _ := syscall.UTF16PtrFromString(title)
	m, _ := syscall.UTF16PtrFromString(msg)
	messageBoxW.Call(0, uintptr(unsafe.Pointer(m)), uintptr(unsafe.Pointer(t)), mbIconError)
}

func serviceStatus() (ready, occupied bool) {
	client := http.Client{Timeout: 800 * time.Millisecond}
	resp, err := client.Get(healthURL)
	if err != nil {
		return false, false
	}
	defer resp.Body.Close()
	var h struct {
		Version       string
		Service       string
		DB            string
		ConfigVersion int
	}
	ok := resp.StatusCode == http.StatusOK && json.NewDecoder(resp.Body).Decode(&h) == nil && h.Service == "bay-bay-server" && h.Version == "3.0" && h.ConfigVersion >= 4 && (localTest != "true" || h.DB == "json")
	return ok, true
}

func firstExisting(paths ...string) string {
	for _, p := range paths {
		if _, err := os.Stat(p); err == nil {
			return p
		}
	}
	return ""
}

func openLog(baseDir string) *os.File {
	dir := filepath.Join(baseDir, "Logs")
	if _, err := os.Stat(dir); err != nil {
		dir = filepath.Join(filepath.Dir(baseDir), "Logs")
	}
	_ = os.MkdirAll(dir, 0o755)
	f, err := os.OpenFile(filepath.Join(dir, "launcher.log"), os.O_CREATE|os.O_WRONLY|os.O_APPEND, 0o644)
	if err != nil {
		return nil
	}
	return f
}

func main() {
	exe, err := os.Executable()
	if err != nil {
		showError("Bay Bay Launcher", "Không xác định được thư mục launcher.")
		return
	}
	exeDir := filepath.Dir(exe)
	logFile := openLog(exeDir)
	if logFile != nil {
		defer logFile.Close()
		fmt.Fprintf(logFile, "\n[%s] Launcher started (%s)\n", time.Now().Format(time.RFC3339), exeDir)
	}
	logf := func(format string, args ...any) {
		if logFile != nil {
			fmt.Fprintf(logFile, "[%s] "+format+"\n", append([]any{time.Now().Format("15:04:05")}, args...)...)
		}
	}

	serverExe := firstExisting(
		filepath.Join(exeDir, "server", "baybay-server"+variant+".exe"),
		filepath.Join(exeDir, "..", "server", "baybay-server"+variant+".exe"),
	)
	gameExe := firstExisting(
		filepath.Join(exeDir, "Windows"+variant, "BayBay.exe"),
		filepath.Join(exeDir, "Builds", "Windows"+variant, "BayBay.exe"),
	)

	if gameExe == "" {
		msg := "Không tìm thấy Builds\\Windows\\BayBay.exe."
		logf("ERROR: %s", msg)
		showError("Bay Bay Launcher", msg)
		return
	}

	apiURL := strings.TrimSpace(os.Getenv("BAYBAY_API_URL"))
	if localTest == "true" {
		apiURL = "http://127.0.0.1:18766"
		healthURL = apiURL + "/api/health"
	}
	var serverCmd *exec.Cmd
	if apiURL != "" && localTest != "true" {
		logf("Using configured API endpoint")
	} else if ready, occupied := serviceStatus(); ready {
		logf("Server already healthy on %s — reusing", healthURL)
	} else if occupied {
		showError("Bay Bay", "Cổng API đang chạy phiên bản khác. Vui lòng đóng bản game cũ trước khi mở lại.")
		return
	} else if serverExe != "" {
		serverDir := filepath.Dir(serverExe)
		serverCmd = exec.Command(serverExe)
		serverCmd.Dir = serverDir
		serverCmd.Env = append(os.Environ(), "BAYBAY_BIND=127.0.0.1")
		if localTest == "true" {
			serverCmd.Env = append(serverCmd.Env, "BAYBAY_PLAYTEST_ONLY=1", "BAYBAY_PORT=18766", "MONGODB_URI=", "BAYBAY_DATA_DIR="+filepath.Join(serverDir, "data", "playtest"))
		}
		serverCmd.SysProcAttr = &syscall.SysProcAttr{CreationFlags: createNoWindow}
		if logFile != nil {
			serverCmd.Stdout = logFile
			serverCmd.Stderr = logFile
		}
		if err := serverCmd.Start(); err != nil {
			logf("WARN: cannot start server: %v", err)
			serverCmd = nil
		} else {
			logf("Started server PID=%d (%s)", serverCmd.Process.Pid, serverExe)
			deadline := time.Now().Add(12 * time.Second)
			ready := false
			for time.Now().Before(deadline) {
				if ok, _ := serviceStatus(); ok {
					ready = true
					break
				}
				time.Sleep(250 * time.Millisecond)
			}
			if ready {
				logf("Server ready on %s", healthURL)
			} else {
				logf("Server did not become ready")
				if localTest == "true" {
					if serverCmd.Process != nil {
						_ = serverCmd.Process.Kill()
					}
					showError("Bay Bay", "Không mở được server chơi thử tại cổng 18766.")
					return
				}
				showError("Bay Bay", "API chưa sẵn sàng. Hãy kiểm tra kết nối hoặc đóng server cũ. Bạn vẫn có thể vào luyện tập.")
			}
		}
	} else {
		logf("WARN: server/baybay-server.exe not found — launching game only")
	}

	gameCmd := exec.Command(gameExe)
	gameCmd.Dir = filepath.Dir(gameExe)
	if apiURL != "" {
		gameCmd.Env = append(os.Environ(), "BAYBAY_API_URL="+apiURL)
	}
	if err := gameCmd.Start(); err != nil {
		msg := fmt.Sprintf("Không mở được game: %v", err)
		logf("ERROR: %s", msg)
		if serverCmd != nil && serverCmd.Process != nil {
			_ = serverCmd.Process.Kill()
		}
		showError("Bay Bay Launcher", msg)
		return
	}
	logf("Launched game PID=%d (%s)", gameCmd.Process.Pid, gameExe)

	// Đợi người chơi đóng game rồi tắt sạch server nền nếu launcher là người mở
	_ = gameCmd.Wait()
	logf("Game closed")

	if serverCmd != nil && serverCmd.Process != nil {
		if err := serverCmd.Process.Kill(); err == nil {
			_, _ = serverCmd.Process.Wait()
			logf("Stopped server PID=%d", serverCmd.Process.Pid)
		}
	}
}
