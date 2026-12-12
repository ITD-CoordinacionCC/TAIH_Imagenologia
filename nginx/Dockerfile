FROM nginx:1.27-alpine

COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY nginx/proxy-api.conf /etc/nginx/snippets/proxy-api.conf
COPY TAIH_Imagenologia_Frontend/ /usr/share/nginx/html/
