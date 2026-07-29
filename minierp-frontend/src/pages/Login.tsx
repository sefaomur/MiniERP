import { useId, useState } from 'react';
import {
  AlertCircle,
  ArrowRight,
  Building2,
  Eye,
  EyeOff,
  Loader2,
  Lock,
  Mail,
  User,
} from 'lucide-react';
import { api, getErrorMessage } from '../services/api';

type AuthMode = 'login' | 'register';

type AuthResponse = {
  token?: string;
  Token?: string;
  fullName?: string;
  FullName?: string;
  role?: string;
  Role?: string;
  tenantId?: string;
  TenantId?: string;
};

const tabs = [
  { value: 'login' as const, label: 'Giriş' },
  { value: 'register' as const, label: 'Kayıt' },
];

export const Login = () => {
  const [mode, setMode] = useState<AuthMode>('login');
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [error, setError] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const errorId = useId();
  const isRegister = mode === 'register';
  const hasError = Boolean(error);

  const switchMode = (next: AuthMode) => {
    if (isLoading || next === mode) return;
    setMode(next);
    setError('');
    setPassword('');
    setShowPassword(false);
  };

  const handleTabKeyDown = (e: React.KeyboardEvent<HTMLDivElement>) => {
    if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
    e.preventDefault();
    switchMode(mode === 'login' ? 'register' : 'login');
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (isLoading) return;
    setError('');
    setIsLoading(true);

    try {
      const endpoint = isRegister ? '/Auth/register' : '/Auth/login';
      const payload = isRegister ? { fullName, email, password } : { email, password };
      const { data } = await api.post<AuthResponse>(endpoint, payload);

      localStorage.setItem('token', data.token || data.Token || '');
      localStorage.setItem(
        'user',
        JSON.stringify({
          fullName: data.fullName || data.FullName,
          role: data.role || data.Role,
          tenantId: data.tenantId || data.TenantId,
        })
      );

      window.location.href = '/';
    } catch (err: unknown) {
      setError(
        getErrorMessage(
          err,
          isRegister ? 'Firma kaydı oluşturulamadı.' : 'Giriş yapılırken bir hata oluştu.'
        )
      );
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="auth-mesh relative isolate flex min-h-screen items-center justify-center overflow-hidden px-4 py-10 sm:px-6">
      <div aria-hidden className="pointer-events-none absolute inset-0">
        <div className="auth-dot-pattern absolute inset-0 opacity-30" />
        <div className="absolute -left-24 -top-32 h-96 w-96 rounded-full bg-brand-300/30 blur-3xl" />
        <div className="absolute -bottom-40 -right-24 h-[28rem] w-[28rem] rounded-full bg-sky-300/25 blur-3xl" />
        <div className="auth-noise absolute inset-0 opacity-[0.16] mix-blend-overlay" />
        <div className="auth-vignette absolute inset-0" />
      </div>

      <div className="relative w-full max-w-[400px] animate-fade-in-up">
        <div className="mb-8 flex flex-col items-center gap-3 text-center">
          <div className="flex h-12 w-12 items-center justify-center rounded-xl bg-brand-600 text-white shadow-lg shadow-brand-600/20 ring-4 ring-white/70">
            <Building2 size={24} aria-hidden />
          </div>
          <p className="text-xl font-bold tracking-tight text-slate-900">MiniERP</p>
        </div>

        <div className="card border-white/80 bg-white/90 p-6 shadow-elevated backdrop-blur-xl sm:p-8">
          <div
            role="tablist"
            aria-label="Oturum seçenekleri"
            onKeyDown={handleTabKeyDown}
            className="mb-6 grid grid-cols-2 gap-1 rounded-xl bg-slate-100/90 p-1"
          >
            {tabs.map(tab => {
              const selected = mode === tab.value;
              return (
                <button
                  key={tab.value}
                  type="button"
                  role="tab"
                  id={`auth-tab-${tab.value}`}
                  aria-selected={selected}
                  aria-controls="auth-panel"
                  tabIndex={selected ? 0 : -1}
                  disabled={isLoading}
                  onClick={() => switchMode(tab.value)}
                  className={`rounded-lg px-3 py-2.5 text-sm font-semibold transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/40 disabled:cursor-not-allowed disabled:opacity-60 ${
                    selected
                      ? 'bg-white text-slate-900 shadow-sm ring-1 ring-slate-200/80'
                      : 'text-slate-500 hover:text-slate-700'
                  }`}
                >
                  {tab.label}
                </button>
              );
            })}
          </div>

          <div id="auth-panel" role="tabpanel" aria-labelledby={`auth-tab-${mode}`}>
            <h1 className="text-xl font-bold tracking-tight text-slate-900">
              {isRegister ? 'Firma hesabı oluştur' : 'Giriş yap'}
            </h1>
            {isRegister && (
              <p className="mt-1.5 text-sm text-slate-500">
                İlk kullanıcı yönetici yetkisiyle başlar.
              </p>
            )}

            {hasError && (
              <div
                id={errorId}
                className="alert-error mt-5"
                role="alert"
                aria-live="assertive"
              >
                <AlertCircle size={18} className="mt-0.5 shrink-0" aria-hidden />
                <span>{error}</span>
              </div>
            )}

            <form onSubmit={handleSubmit} className="mt-5 space-y-4">
              {isRegister && (
                <div>
                  <label htmlFor="fullName" className="field-label">
                    Ad soyad
                  </label>
                  <div className="relative">
                    <User
                      size={18}
                      aria-hidden
                      className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
                    />
                    <input
                      id="fullName"
                      type="text"
                      required
                      disabled={isLoading}
                      autoComplete="name"
                      maxLength={150}
                      aria-invalid={hasError || undefined}
                      aria-describedby={hasError ? errorId : undefined}
                      className={`field-input field-input-icon ${hasError ? 'field-input-error' : ''}`}
                      placeholder="Adınız Soyadınız"
                      value={fullName}
                      onChange={e => setFullName(e.target.value)}
                    />
                  </div>
                </div>
              )}

              <div>
                <label htmlFor="email" className="field-label">
                  E-posta
                </label>
                <div className="relative">
                  <Mail
                    size={18}
                    aria-hidden
                    className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
                  />
                  <input
                    id="email"
                    type="email"
                    required
                    disabled={isLoading}
                    autoComplete="email"
                    aria-invalid={hasError || undefined}
                    aria-describedby={hasError ? errorId : undefined}
                    className={`field-input field-input-icon ${hasError ? 'field-input-error' : ''}`}
                    placeholder="ornek@sirket.com"
                    value={email}
                    onChange={e => setEmail(e.target.value)}
                  />
                </div>
              </div>

              <div>
                <label htmlFor="password" className="field-label">
                  Şifre
                </label>
                <div className="relative">
                  <Lock
                    size={18}
                    aria-hidden
                    className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
                  />
                  <input
                    id="password"
                    type={showPassword ? 'text' : 'password'}
                    required
                    disabled={isLoading}
                    minLength={isRegister ? 6 : undefined}
                    autoComplete={isRegister ? 'new-password' : 'current-password'}
                    aria-invalid={hasError || undefined}
                    aria-describedby={
                      hasError ? errorId : isRegister ? 'password-hint' : undefined
                    }
                    className={`field-input field-input-icon pr-11 ${hasError ? 'field-input-error' : ''}`}
                    placeholder="••••••••"
                    value={password}
                    onChange={e => setPassword(e.target.value)}
                  />
                  <button
                    type="button"
                    disabled={isLoading}
                    onClick={() => setShowPassword(v => !v)}
                    aria-label={showPassword ? 'Şifreyi gizle' : 'Şifreyi göster'}
                    aria-pressed={showPassword}
                    className="absolute right-2 top-1/2 -translate-y-1/2 rounded-md p-1.5 text-slate-400 transition hover:bg-slate-100 hover:text-slate-600 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-brand-500/30 disabled:cursor-not-allowed disabled:opacity-50"
                  >
                    {showPassword ? <EyeOff size={18} aria-hidden /> : <Eye size={18} aria-hidden />}
                  </button>
                </div>
                {isRegister && (
                  <p id="password-hint" className="field-hint">
                    En az 6 karakter
                  </p>
                )}
              </div>

              <button type="submit" disabled={isLoading} className="btn-primary mt-1 w-full py-3">
                {isLoading ? (
                  <>
                    <Loader2 size={18} className="animate-spin" aria-hidden />
                    {isRegister ? 'Oluşturuluyor…' : 'Giriş yapılıyor…'}
                  </>
                ) : (
                  <>
                    {isRegister ? 'Hesabı oluştur' : 'Giriş yap'}
                    <ArrowRight size={18} aria-hidden />
                  </>
                )}
              </button>
            </form>
          </div>
        </div>

        <p className="mt-6 text-center text-xs text-slate-400">
          © {new Date().getFullYear()} MiniERP
        </p>
      </div>
    </div>
  );
};
