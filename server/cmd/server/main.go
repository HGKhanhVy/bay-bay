package main

import (
	"context"
	"log"
	"net/http"
	"os"
	"os/signal"
	"path/filepath"
	"strings"
	"syscall"
	"time"

	"baybay-server/internal/auth"
	"baybay-server/internal/envload"
	"baybay-server/internal/httpapi"
	"baybay-server/internal/store"
)

func main() {
	// Load .env from working directory or next to executable (does not overwrite existing OS env vars)
	playtest := os.Getenv("BAYBAY_PLAYTEST_ONLY") == "1"
	if !playtest {
		_ = envload.LoadFile(".env")
		if exe, err := os.Executable(); err == nil {
			_ = envload.LoadFile(filepath.Join(filepath.Dir(exe), ".env"))
		}

	}
	port := env("BAYBAY_PORT", "8080")
	dataDir := env("BAYBAY_DATA_DIR", "data")
	mongoURI := strings.TrimSpace(os.Getenv("MONGODB_URI"))
	mongoDB := env("MONGODB_DB", "baybay")
	if playtest {
		mongoURI = ""
	}

	var st store.Store
	var closeDB func(context.Context) error

	if mongoURI != "" {
		ms, err := store.NewMongoStore(context.Background(), mongoURI, mongoDB)
		if err != nil {
			log.Fatalf("init mongodb: %v", err)
		}
		st = ms
		closeDB = ms.Close
		log.Printf("Connected to MongoDB (db=%s, col=users)", ms.DBName())
	} else {
		js, err := store.NewJSONStore(filepath.Join(dataDir, "users.json"))
		if err != nil {
			log.Fatalf("init json store: %v", err)
		}
		st = js
		log.Printf("MONGODB_URI not set — using local JSON store (%s)", filepath.Join(dataDir, "users.json"))
	}

	var secret []byte
	if s := strings.TrimSpace(os.Getenv("BAYBAY_JWT_SECRET")); s != "" {
		secret = []byte(s)
	} else {
		var err error
		secret, err = store.LoadOrCreateSecret(filepath.Join(dataDir, "secret.key"))
		if err != nil {
			log.Fatalf("init secret: %v", err)
		}
	}

	if err := st.SeedAircrafts(store.DefaultAircrafts()); err != nil {
		log.Fatalf("seed aircrafts: %v", err)
	}
	log.Printf("Seeded %d aircrafts (rank=0: 8, rank=1: 6)", len(store.DefaultAircrafts()))

	now := time.Now().UTC()
	if err := st.SeedBanners(store.DefaultBanners(now)); err != nil {
		log.Fatalf("seed banners: %v", err)
	}
	log.Printf("Seeded %d gacha banners (std_s1, lim_s1)", len(store.DefaultBanners(now)))

	tokens := auth.NewTokenManager(secret, 7*24*time.Hour)
	srv := &http.Server{
		Addr:              env("BAYBAY_BIND", "") + ":" + port,
		Handler:           httpapi.New(st, tokens),
		ReadHeaderTimeout: 5 * time.Second,
		ReadTimeout:       10 * time.Second,
		WriteTimeout:      25 * time.Second,
		IdleTimeout:       60 * time.Second,
	}

	go func() {
		log.Printf("Bay Bay server listening on http://127.0.0.1:%s (db=%s)", port, st.Backend())
		if err := srv.ListenAndServe(); err != nil && err != http.ErrServerClosed {
			log.Fatalf("listen: %v", err)
		}
	}()

	stop := make(chan os.Signal, 1)
	signal.Notify(stop, syscall.SIGINT, syscall.SIGTERM)
	<-stop

	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Second)
	defer cancel()
	_ = srv.Shutdown(ctx)
	if closeDB != nil {
		_ = closeDB(ctx)
	}
	log.Println("Bay Bay server stopped")
}

func env(key, fallback string) string {
	if v := strings.TrimSpace(os.Getenv(key)); v != "" {
		return v
	}
	return fallback
}
