# Stage 1: Build the React application
FROM node:20-alpine AS builder

# Define an argument for the API URL so it can be baked in at build time
ARG VITE_IDENTITY_API_URL
ARG VITE_DOCUMENT_API_URL

# Set the working directory
WORKDIR /app

# Copy package files
COPY package.json package-lock.json* ./

# Install dependencies cleanly
RUN npm ci || npm install

# Copy project files
COPY . .

# Set ENV variables for Vite build process
ENV VITE_IDENTITY_API_URL=$VITE_IDENTITY_API_URL
ENV VITE_DOCUMENT_API_URL=$VITE_DOCUMENT_API_URL

# Build the app with Vite
RUN npm run build

# Stage 2: Serve the app with Nginx
FROM nginx:alpine

# Copy the built assets from the builder stage to Nginx's default public directory
COPY --from=builder /app/dist /usr/share/nginx/html

# Provide a custom Nginx configuration to support React Router (SPA)
# This routes all 404s to index.html so React Router takes over.
COPY nginx.conf /etc/nginx/conf.d/default.conf

# Expose port 80
EXPOSE 80

# Start Nginx
CMD ["nginx", "-g", "daemon off;"]
