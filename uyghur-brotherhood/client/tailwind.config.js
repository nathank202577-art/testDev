/** @type {import('tailwindcss').Config} */
export default {
  content: ['./index.html', './src/**/*.{js,jsx}'],
  darkMode: 'class',
  theme: {
    extend: {
      colors: {
        navy:  '#0C2340',
        gold:  '#C9952A',
        cream: '#F5F2EC',
      },
    },
  },
  plugins: [],
};
