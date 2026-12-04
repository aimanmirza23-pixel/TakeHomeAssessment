const target = process.env.API_HTTP || 'http://localhost:5051';

module.exports = {
  '/api/**': {
    target,
    changeOrigin: true,
  },
};
