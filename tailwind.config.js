/** @type {import('tailwindcss').Config} */
module.exports = {
    content: [
        "./Views/**/*.cshtml",
        "./Pages/**/*.cshtml",
        "./wwwroot/**/*.js"
    ],
    theme: {
        extend: {
            // SIDEBAR COLORS - Dark sidebar navigation
            colors: {
                primary: {
                    50: '#f0f9ff', 100: '#e0f2fe', 200: '#bae6fd',
                    300: '#7dd3fc', 400: '#38bdf8', 500: '#0ea5e9',
                    600: '#0284c7', 700: '#0369a1', 800: '#075985', 900: '#0c4a6e'
                },
                sidebar: {
                    bg: '#0f172a',        // Slate 900 - Main background
                    hover: '#1e293b',     // Slate 800 - Hover state
                    active: '#334155',    // Slate 700 - Active state
                    border: '#334155',    // Slate 700 - Borders
                    text: '#f1f5f9',      // Slate 100 - Primary text
                    muted: '#94a3b8',     // Slate 400 - Muted text
                },
                // DARK THEME - For dark pages like CMT Induction
                dark: {
                    bg: '#020617',        // Slate 950 - Main page background
                    surface: '#0f172a',   // Slate 900 - Card/panel background
                    elevated: '#1e293b',  // Slate 800 - Elevated elements
                    border: '#1e293b',    // Slate 800 - Borders
                    text: '#f8fafc',      // Slate 50 - Primary text
                    muted: '#94a3b8',     // Slate 400 - Secondary text
                    subtle: '#475569',    // Slate 600 - Subtle elements
                },
                industrial: {
                    50: '#f0f9ff',
                    100: '#e0f2fe',
                    500: '#0ea5e9',
                    600: '#0284c7',
                    700: '#0369a1',
                    800: '#075985',
                    900: '#0c4a6e',
                    950: '#082f49',
                }
            },

            fontFamily: {
                sans: ['Inter', 'system-ui', 'sans-serif'],
                mono: ['JetBrains Mono', 'monospace'],
            },

            // KEYFRAMES
            keyframes: {
                blob: {
                    '0%': { transform: 'translate(0px, 0px) scale(1)' },
                    '33%': { transform: 'translate(30px, -50px) scale(1.1)' },
                    '66%': { transform: 'translate(-20px, 20px) scale(0.9)' },
                    '100%': { transform: 'translate(0px, 0px) scale(1)' },
                },
                fadeIn: {
                    '0%': { opacity: '0' },
                    '100%': { opacity: '1' },
                },
                slideUp: {
                    '0%': { transform: 'translateY(30px)', opacity: '0' },
                    '100%': { transform: 'translateY(0)', opacity: '1' },
                },
                shake: {
                    '0%, 100%': { transform: 'translateX(0)' },
                    '10%, 30%, 50%, 70%, 90%': { transform: 'translateX(-5px)' },
                    '20%, 40%, 60%, 80%': { transform: 'translateX(5px)' },
                },
                fadeInDown: {
                    '0%': { opacity: '0', transform: 'translateY(-20px)' },
                    '100%': { opacity: '1', transform: 'translateY(0)' }
                },
                fadeInUp: {
                    '0%': { opacity: '0', transform: 'translateY(20px)' },
                    '100%': { opacity: '1', transform: 'translateY(0)' }
                },
                modalIn: {
                    '0%': { opacity: '0', transform: 'scale(0.95)' },
                    '100%': { opacity: '1', transform: 'scale(1)' }
                },
                slideInRight: {
                    '0%': { transform: 'translateX(100%)', opacity: '0' },
                    '100%': { transform: 'translateX(0)', opacity: '1' }
                },
            },

            // ANIMATIONS
            animation: {
                blob: 'blob 7s infinite',
                'fade-in': 'fadeIn 0.5s ease-out',
                'slide-up': 'slideUp 0.6s ease-out',
                shake: 'shake 0.5s ease-in-out',
                'pulse-slow': 'pulse 3s cubic-bezier(0.4, 0, 0.6, 1) infinite',
                'fade-in-down': 'fadeInDown 0.5s ease-out',
                'fade-in-up': 'fadeInUp 0.5s ease-out',
                'modal-in': 'modalIn 0.3s ease-out',
                'slide-in-right': 'slideInRight 0.3s ease-out'
            },
        },
    },
    plugins: [],
    variants: {
        extend: {
            display: ['print'],
            visibility: ['print'],
            backgroundColor: ['print'],
            textColor: ['print'],
            borderColor: ['print'],
            borderWidth: ['print'],
            padding: ['print'],
            margin: ['print'],
            width: ['print'],
            maxWidth: ['print'],
        },
    },
}