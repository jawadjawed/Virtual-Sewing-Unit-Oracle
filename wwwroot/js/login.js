@model LoginViewModel
@{
    Layout = null;
}

< !DOCTYPE html >
    <html lang="en" class="antialiased">
        <head>
            <meta charset="utf-8" />
            <meta name="viewport" content="width=device-width, initial-scale=1.0" />
            <title>Virtual Machine UNIT | Lucky Knits PVT LTD</title>

            <!-- Tailwind CSS -->
            <link rel="stylesheet" href="~/css/output.css" />
            <link rel="stylesheet" href="~/css/FontAwsome.css" />

            <!-- Google Fonts -->
            <link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700;800&display=swap" rel="stylesheet">

                <!-- Lucide Icons -->
                <script src="https://unpkg.com/lucide@latest"></script>

                

                <style>
                    .glass-effect {
                        background: rgba(255, 255, 255, 0.95);
                    backdrop-filter: blur(10px);
                    -webkit-backdrop-filter: blur(10px);
        }

                    .input-group:focus-within label {
                        transform: translateY(-1.5rem) scale(0.85);
                    color: #4f46e5;
        }

                    .input-group label {
                        transition: all 0.3s ease;
        }

                    .floating-input:not(:placeholder-shown) + label {
                        transform: translateY(-1.5rem) scale(0.85);
        }

                    /* Custom scrollbar */
                    ::-webkit-scrollbar {
                        width: 8px;
        }
                    ::-webkit-scrollbar-track {
                        background: #f1f1f1;
        }
                    ::-webkit-scrollbar-thumb {
                        background: #888;
                    border-radius: 4px;
        }
                    ::-webkit-scrollbar-thumb:hover {
                        background: #555;
        }
                </style>
        </head>
        <body class="min-h-screen bg-gradient-to-br from-slate-900 via-purple-900 to-slate-900 flex items-center justify-center p-4 relative overflow-hidden">

            <!-- Animated Background Elements -->
            <div class="absolute inset-0 overflow-hidden pointer-events-none">
                <div class="absolute top-0 left-1/4 w-96 h-96 bg-purple-500 rounded-full mix-blend-multiply filter blur-xl opacity-30 animate-blob"></div>
                <div class="absolute top-0 right-1/4 w-96 h-96 bg-indigo-500 rounded-full mix-blend-multiply filter blur-xl opacity-30 animate-blob animation-delay-2000"></div>
                <div class="absolute -bottom-32 left-1/3 w-96 h-96 bg-pink-500 rounded-full mix-blend-multiply filter blur-xl opacity-30 animate-blob animation-delay-4000"></div>

                <!-- Grid Pattern Overlay -->
                <div class="absolute inset-0 bg-[url('data:image/svg+xml,%3Csvg width=\'60\' height=\'60\' viewBox=\'0 0 60 60\' xmlns=\'http://www.w3.org/2000/svg\'%3E%3Cg fill=\'none\' fill-rule=\'evenodd\'%3E%3Cg fill=\'%239C92AC\' fill-opacity=\'0.05\'%3E%3Cpath d=\'M36 34v-4h-2v4h-4v2h4v4h2v-4h4v-2h-4zm0-30V0h-2v4h-4v2h4v4h2V6h4V4h-4zM6 34v-4H4v4H0v2h4v4h2v-4h4v-2H6zM6 4V0H4v4H0v2h4v4h2V6h4V4H6z\'/%3E%3C/g%3E%3C/g%3E%3C/svg%3E')] opacity-20"></div>
            </div>

            <!-- Main Container -->
            <div class="relative w-full max-w-md animate-slide-up">

                <!-- Logo Section -->
                <div class="text-center mb-8 animate-fade-in">
                    <div class="inline-flex items-center justify-center w-20 h-20 rounded-2xl bg-gradient-to-tr from-indigo-500 to-purple-600 shadow-2xl mb-4 transform hover:scale-105 transition-transform duration-300">
                        <i data-lucide="cpu" class="w-10 h-10 text-white"></i>
                    </div>
                    <h1 class="text-3xl font-bold text-white mb-1 tracking-tight">Lucky Knits PVT LTD</h1>
                    <p class="text-purple-200 text-sm font-medium tracking-wide uppercase">Virtual Machine Unit</p>
                </div>

                <!-- Login Card -->
                <div class="glass-effect rounded-3xl shadow-2xl border border-white/20 p-8 relative overflow-hidden">
                    <!-- Shine Effect -->
                    <div class="absolute top-0 left-0 right-0 h-1 bg-gradient-to-r from-transparent via-indigo-500 to-transparent opacity-50"></div>

                    <!-- Alert Box -->
                    <div id="alertBox" class="hidden mb-6 rounded-xl p-4 text-sm font-medium transition-all duration-300 transform">
                        <div class="flex items-center gap-2">
                            <i data-lucide="alert-circle" class="w-5 h-5 flex-shrink-0"></i>
                            <span id="alertMessage"></span>
                        </div>
                    </div>

                    <form id="loginForm" class="space-y-6">
                        <!-- Email Field -->
                        <div class="input-group relative">
                            <input type="email"
                                id="Email"
                                name="Email"
                                asp-for="Email"
                                class="floating-input w-full px-4 py-4 bg-slate-50 border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:border-transparent transition-all duration-300 text-slate-800 placeholder-transparent peer"
                                placeholder="Email"
                                required>
                                <label for="Email"
                                    class="absolute left-4 top-4 text-slate-500 text-sm font-medium pointer-events-none origin-left">
                                    Email Address
                                </label>
                                <div class="absolute right-4 top-4 text-slate-400">
                                    <i data-lucide="mail" class="w-5 h-5"></i>
                                </div>
                        </div>

                        <!-- Password Field -->
                        <div class="input-group relative">
                            <input type="password"
                                id="Password"
                                name="Password"
                                asp-for="Password"
                                class="floating-input w-full px-4 py-4 bg-slate-50 border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-indigo-500 focus:border-transparent transition-all duration-300 text-slate-800 placeholder-transparent peer pr-12"
                                placeholder="Password"
                                required>
                                <label for="Password"
                                    class="absolute left-4 top-4 text-slate-500 text-sm font-medium pointer-events-none origin-left">
                                    Password
                                </label>
                                <button type="button"
                                    id="togglePassword"
                                    class="absolute right-4 top-4 text-slate-400 hover:text-indigo-600 transition-colors focus:outline-none">
                                    <i data-lucide="eye-off" class="w-5 h-5" id="eyeIcon"></i>
                                </button>
                        </div>

                        <!-- Caps Lock Warning -->
                        <div id="capsWarning" class="hidden items-center gap-2 text-amber-600 text-sm font-medium animate-fade-in">
                            <i data-lucide="alert-triangle" class="w-4 h-4"></i>
                            <span>Caps Lock is ON</span>
                        </div>

                        <!-- Remember Me -->
                        <div class="flex items-center justify-between">
                            <label class="flex items-center gap-3 cursor-pointer group">
                                <div class="relative">
                                    <input type="checkbox"
                                        id="RememberMe"
                                        name="RememberMe"
                                        asp-for="RememberMe"
                                        class="peer sr-only">
                                        <div class="w-5 h-5 border-2 border-slate-300 rounded transition-all duration-200 peer-checked:bg-indigo-600 peer-checked:border-indigo-600 group-hover:border-indigo-400"></div>
                                        <i data-lucide="check" class="w-3 h-3 text-white absolute top-1 left-1 opacity-0 peer-checked:opacity-100 transition-opacity duration-200"></i>
                                </div>
                                <span class="text-slate-600 text-sm font-medium select-none group-hover:text-slate-800 transition-colors">Remember me</span>
                            </label>

                            <a href="#" class="text-sm font-semibold text-indigo-600 hover:text-indigo-700 transition-colors hover:underline">
                                Forgot password?
                            </a>
                        </div>

                        <!-- Submit Button -->
                        <button type="submit"
                            id="submitBtn"
                            class="group relative w-full py-4 px-6 bg-gradient-to-r from-indigo-600 to-purple-600 hover:from-indigo-700 hover:to-purple-700 text-white font-semibold rounded-xl shadow-lg shadow-indigo-500/30 transform hover:-translate-y-0.5 transition-all duration-200 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-indigo-500 overflow-hidden">
                            <span class="absolute inset-0 bg-white/20 group-hover:translate-x-full transition-transform duration-500 -skew-x-12 -translate-x-full"></span>
                            <span class="relative flex items-center justify-center gap-2">
                                <span id="btnText">Sign In</span>
                                <svg id="loader" class="hidden animate-spin h-5 w-5 text-white" xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24">
                                    <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                                    <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
                                </svg>
                                <i data-lucide="arrow-right" class="w-5 h-5 group-hover:translate-x-1 transition-transform" id="btnIcon"></i>
                            </span>
                        </button>
                    </form>

                    <!-- Footer -->
                    <div class="mt-8 pt-6 border-t border-slate-100 text-center">
                        <p class="text-slate-500 text-xs">
                            Protected by industry-standard security protocols
                        </p>
                        <div class="flex justify-center gap-4 mt-3">
                            <i data-lucide="shield-check" class="w-5 h-5 text-emerald-500" title="Secure"></i>
                            <i data-lucide="lock" class="w-5 h-5 text-indigo-500" title="Encrypted"></i>
                            <i data-lucide="server" class="w-5 h-5 text-purple-500" title="Protected"></i>
                        </div>
                    </div>
                </div>

                <!-- Version -->
                <div class="text-center mt-6 text-white/40 text-xs">
                    Version 2.0.1 | Virtual Machine Management System
                </div>
            </div>

            <script>
        // Initialize Lucide icons
                lucide.createIcons();

                // Form elements
                const form = document.getElementById('loginForm');
                const alertBox = document.getElementById('alertBox');
                const alertMessage = document.getElementById('alertMessage');
                const submitBtn = document.getElementById('submitBtn');
                const btnText = document.getElementById('btnText');
                const btnIcon = document.getElementById('btnIcon');
                const loader = document.getElementById('loader');
                const passwordInput = document.getElementById('Password');
                const togglePassword = document.getElementById('togglePassword');
                const eyeIcon = document.getElementById('eyeIcon');
                const capsWarning = document.getElementById('capsWarning');

                // Show alert function
                function showAlert(message, type = 'error') {
                    alertMessage.textContent = message;
                alertBox.classList.remove('hidden', 'bg-red-50', 'text-red-700', 'border-red-200', 'bg-emerald-50', 'text-emerald-700', 'border-emerald-200');

                if (type === 'success') {
                    alertBox.classList.add('bg-emerald-50', 'text-emerald-700', 'border', 'border-emerald-200');
            } else {
                    alertBox.classList.add('bg-red-50', 'text-red-700', 'border', 'border-red-200', 'animate-shake');
                setTimeout(() => alertBox.classList.remove('animate-shake'), 500);
            }

                alertBox.classList.remove('hidden');
                alertBox.classList.add('animate-fade-in');
        }

        // Toggle password visibility
        togglePassword.addEventListener('click', () => {
            const type = passwordInput.getAttribute('type') === 'password' ? 'text' : 'password';
                passwordInput.setAttribute('type', type);

                // Update icon
                eyeIcon.setAttribute('data-lucide', type === 'password' ? 'eye-off' : 'eye');
                lucide.createIcons();
        });

        // Caps lock detection
        passwordInput.addEventListener('keyup', (e) => {
            if (e.getModifierState('CapsLock')) {
                    capsWarning.classList.remove('hidden');
                capsWarning.classList.add('flex');
            } else {
                    capsWarning.classList.add('hidden');
                capsWarning.classList.remove('flex');
            }
        });

        passwordInput.addEventListener('blur', () => {
                    capsWarning.classList.add('hidden');
                capsWarning.classList.remove('flex');
        });

        // Form submission
        form.addEventListener('submit', async (e) => {
                    e.preventDefault();

                // Reset UI
                alertBox.classList.add('hidden');
                submitBtn.disabled = true;
                btnText.textContent = 'Signing in...';
                btnIcon.classList.add('hidden');
                loader.classList.remove('hidden');
                submitBtn.classList.add('cursor-not-allowed', 'opacity-80');

                // Get form data
                const formData = new FormData(form);
                const params = new URLSearchParams();
                params.append('Email', formData.get('Email'));
                params.append('Password', formData.get('Password'));
                params.append('RememberMe', formData.get('RememberMe') === 'on');

                try {
                const response = await fetch('/Account/Login', {
                    method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded',
                'Accept': 'application/json'
                    },
                body: params
                });

                const data = await response.json();

                if (data.success) {
                    showAlert('Login successful! Redirecting...', 'success');

                // Success animation
                submitBtn.classList.remove('from-indigo-600', 'to-purple-600');
                submitBtn.classList.add('from-emerald-500', 'to-teal-500');
                    
                    setTimeout(() => {
                    window.location.href = data.redirectUrl || '/MachineBrands';
                    }, 800);
                } else {
                    showAlert(data.message || 'Login failed. Please check your credentials.');
                resetButton();
                }
            } catch (error) {
                    console.error('Error:', error);
                showAlert('An error occurred. Please try again.');
                resetButton();
            }
        });

                function resetButton() {
                    submitBtn.disabled = false;
                btnText.textContent = 'Sign In';
                btnIcon.classList.remove('hidden');
                loader.classList.add('hidden');
                submitBtn.classList.remove('cursor-not-allowed', 'opacity-80');
        }

        // Input animations
        document.querySelectorAll('.floating-input').forEach(input => {
                    input.addEventListener('focus', () => {
                        input.parentElement.classList.add('scale-[1.02]');
                    });
            
            input.addEventListener('blur', () => {
                    input.parentElement.classList.remove('scale-[1.02]');
            });
        });
            </script>
        </body>
    </html>