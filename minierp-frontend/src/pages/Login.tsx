import { useState } from 'react';
import { Lock, Mail, Building2, AlertCircle } from 'lucide-react';
import { api, getErrorMessage } from '../services/api';

export const Login = () => {
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [isLoading, setIsLoading] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setIsLoading(true);

    try {
      // Backend'deki Auth/login uç noktasına verileri gönderiyoruz
      const response = await api.post('/Auth/login', { email, password });
      
      // Gelen o karmaşık Token'ı tarayıcının yerel hafızasına (Kasa) kaydediyoruz
// Gelen o karmaşık Token'ı kaydediyoruz
      localStorage.setItem('token', response.data.token || response.data.Token);

      // Kullanıcı bilgilerini güvenli bir şekilde kaydediyoruz
      localStorage.setItem('user', JSON.stringify({
        fullName: response.data.fullName || response.data.FullName,
        role: response.data.role || response.data.Role,
        tenantId: response.data.tenantId || response.data.TenantId
      }));

      // Başarılı olursa sayfayı yenileyip sistemi başlatıyoruz
      window.location.href = '/';
      
    } catch (err: unknown) {
      setError(getErrorMessage(err, 'Giriş yapılırken bir hata oluştu.'));
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col justify-center items-center p-4">
      <div className="max-w-md w-full bg-white rounded-2xl shadow-xl overflow-hidden">
        
        {/* Üst Kısım / Logo */}
        <div className="bg-slate-900 p-8 text-center">
          <div className="w-16 h-16 bg-blue-500 rounded-2xl flex items-center justify-center mx-auto mb-4 shadow-lg">
            <Building2 size={32} className="text-white" />
          </div>
          <h1 className="text-2xl font-bold text-white mb-2">MiniERP Sistemine Giriş</h1>
          <p className="text-slate-400 text-sm">Lütfen hesap bilgilerinizi giriniz.</p>
        </div>

        {/* Form Kısmı */}
        <div className="p-8">
          {error && (
            <div className="bg-red-50 text-red-600 p-3 rounded-lg flex items-center gap-2 mb-6 text-sm border border-red-200">
              <AlertCircle size={18} />
              {error}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-5">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">E-Posta Adresi</label>
              <div className="relative">
                <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                  <Mail size={18} className="text-slate-400" />
                </div>
                <input
                  type="email" required
                  className="w-full pl-10 pr-3 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
                  placeholder="ornek@sirket.com"
                  value={email} onChange={(e) => setEmail(e.target.value)}
                />
              </div>
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">Şifre</label>
              <div className="relative">
                <div className="absolute inset-y-0 left-0 pl-3 flex items-center pointer-events-none">
                  <Lock size={18} className="text-slate-400" />
                </div>
                <input
                  type="password" required
                  className="w-full pl-10 pr-3 py-2 border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-blue-500"
                  placeholder="••••••••"
                  value={password} onChange={(e) => setPassword(e.target.value)}
                />
              </div>
            </div>

            <button
              type="submit" disabled={isLoading}
              className="w-full bg-blue-600 hover:bg-blue-700 text-white font-medium py-2.5 rounded-lg transition duration-200 disabled:opacity-50"
            >
              {isLoading ? 'Giriş Yapılıyor...' : 'Sisteme Giriş Yap'}
            </button>
          </form>
        </div>
        
      </div>
    </div>
  );
};