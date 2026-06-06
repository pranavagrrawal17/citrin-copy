const http = require('http');

const TARGET_HOST = '103.174.103.61';
const TARGET_PORT = 5055;
const PORT = 5056;

const server = http.createServer((req, res) => {
  const options = {
    hostname: TARGET_HOST,
    port: TARGET_PORT,
    path: req.url,
    method: req.method,
    headers: {
      ...req.headers,
      host: `${TARGET_HOST}:${TARGET_PORT}`
    }
  };

  const proxyReq = http.request(options, (proxyRes) => {
    res.writeHead(proxyRes.statusCode, proxyRes.headers);
    proxyRes.pipe(res, { end: true });
  });

  req.pipe(proxyReq, { end: true });

  proxyReq.on('error', (err) => {
    console.error('Proxy request error:', err);
    res.writeHead(502);
    res.end('Bad Gateway');
  });
});

server.listen(PORT, () => {
  console.log(`Proxy server listening on port ${PORT} -> http://${TARGET_HOST}:${TARGET_PORT}`);
});
