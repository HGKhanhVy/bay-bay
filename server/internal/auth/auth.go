package auth

import (
	"crypto/hmac"
	"crypto/pbkdf2"
	"crypto/rand"
	"crypto/sha256"
	"crypto/subtle"
	"encoding/base64"
	"encoding/hex"
	"encoding/json"
	"errors"
	"fmt"
	"net/mail"
	"strconv"
	"strings"
	"time"
	"unicode"
	"unicode/utf8"
)

const (
	pbkdf2Iterations = 120_000
	pbkdf2KeyLen     = 32
	saltLen          = 16
	MinDisplayName   = 3
	MaxDisplayName   = 14
	MinPassword      = 6
)

var (
	ErrInvalidToken = errors.New("token không hợp lệ hoặc đã hết hạn")
)

// HashPassword creates a salted PBKDF2-SHA256 encoded password string.
func HashPassword(password string) (string, error) {
	salt := make([]byte, saltLen)
	if _, err := rand.Read(salt); err != nil {
		return "", err
	}
	dk, err := pbkdf2.Key(sha256.New, password, salt, pbkdf2Iterations, pbkdf2KeyLen)
	if err != nil {
		return "", err
	}
	return fmt.Sprintf("pbkdf2$%d$%s$%s",
		pbkdf2Iterations,
		base64.RawStdEncoding.EncodeToString(salt),
		base64.RawStdEncoding.EncodeToString(dk),
	), nil
}

// VerifyPassword compares a plaintext password against a stored PBKDF2 hash in constant time.
func VerifyPassword(password, encoded string) bool {
	parts := strings.Split(encoded, "$")
	if len(parts) != 4 || parts[0] != "pbkdf2" {
		return false
	}
	iters, err := strconv.Atoi(parts[1])
	if err != nil || iters < 10_000 || iters > 1_000_000 {
		return false
	}
	salt, err := base64.RawStdEncoding.DecodeString(parts[2])
	if err != nil || len(salt) < 8 {
		return false
	}
	want, err := base64.RawStdEncoding.DecodeString(parts[3])
	if err != nil || len(want) == 0 {
		return false
	}
	got, err := pbkdf2.Key(sha256.New, password, salt, iters, len(want))
	if err != nil {
		return false
	}
	return subtle.ConstantTimeCompare(got, want) == 1
}

// CleanDisplayName trims and removes control / angle-bracket characters (matches NetGame.Clean).
func CleanDisplayName(raw string) (string, error) {
	var b strings.Builder
	for _, r := range strings.TrimSpace(raw) {
		if unicode.IsControl(r) || r == '<' || r == '>' {
			continue
		}
		b.WriteRune(r)
	}
	s := strings.TrimSpace(b.String())
	n := utf8.RuneCountInString(s)
	if n < MinDisplayName || n > MaxDisplayName {
		return "", fmt.Errorf("Tên phi công phải từ %d đến %d ký tự.", MinDisplayName, MaxDisplayName)
	}
	return s, nil
}

// NormalizeEmail validates and lowercases an email address.
func NormalizeEmail(raw string) (string, error) {
	s := strings.ToLower(strings.TrimSpace(raw))
	if s == "" || len(s) > 120 {
		return "", errors.New("Email không hợp lệ.")
	}
	addr, err := mail.ParseAddress(s)
	if err != nil || addr.Address != s || !strings.Contains(s, ".") {
		return "", errors.New("Email không hợp lệ.")
	}
	return s, nil
}

// ValidatePassword checks minimum password length.
func ValidatePassword(password string) error {
	if utf8.RuneCountInString(password) < MinPassword {
		return fmt.Errorf("Mật khẩu phải có ít nhất %d ký tự.", MinPassword)
	}
	if len(password) > 128 {
		return errors.New("Mật khẩu quá dài.")
	}
	return nil
}

// NewID generates a random 16-byte hex identifier.
func NewID() (string, error) {
	buf := make([]byte, 16)
	if _, err := rand.Read(buf); err != nil {
		return "", err
	}
	return hex.EncodeToString(buf), nil
}

// Claims represents signed session token data.
type Claims struct {
	UserID      string `json:"uid"`
	DisplayName string `json:"name"`
	ExpiresAt   int64  `json:"exp"`
}

// TokenManager signs and verifies HMAC-SHA256 bearer tokens.
type TokenManager struct {
	secret []byte
	ttl    time.Duration
}

func NewTokenManager(secret []byte, ttl time.Duration) *TokenManager {
	if ttl <= 0 {
		ttl = 7 * 24 * time.Hour
	}
	cp := make([]byte, len(secret))
	copy(cp, secret)
	return &TokenManager{secret: cp, ttl: ttl}
}

func (m *TokenManager) Issue(userID, displayName string) (string, int64, error) {
	exp := time.Now().Add(m.ttl).Unix()
	payload, err := json.Marshal(Claims{
		UserID:      userID,
		DisplayName: displayName,
		ExpiresAt:   exp,
	})
	if err != nil {
		return "", 0, err
	}
	body := base64.RawURLEncoding.EncodeToString(payload)
	sig := m.sign(body)
	return body + "." + sig, exp, nil
}

func (m *TokenManager) Verify(token string) (*Claims, error) {
	body, sig, ok := strings.Cut(strings.TrimSpace(token), ".")
	if !ok || body == "" || sig == "" {
		return nil, ErrInvalidToken
	}
	wantSig := m.sign(body)
	if !hmac.Equal([]byte(sig), []byte(wantSig)) {
		return nil, ErrInvalidToken
	}
	raw, err := base64.RawURLEncoding.DecodeString(body)
	if err != nil {
		return nil, ErrInvalidToken
	}
	var c Claims
	if err := json.Unmarshal(raw, &c); err != nil {
		return nil, ErrInvalidToken
	}
	if c.UserID == "" || time.Now().Unix() >= c.ExpiresAt {
		return nil, ErrInvalidToken
	}
	return &c, nil
}

func (m *TokenManager) sign(body string) string {
	mac := hmac.New(sha256.New, m.secret)
	mac.Write([]byte(body))
	return base64.RawURLEncoding.EncodeToString(mac.Sum(nil))
}
