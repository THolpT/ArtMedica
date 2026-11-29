const API_BASE = (
    import.meta.env.VITE_API_URL as string | undefined
)?.replace(/\/+$/, '') ?? 'http://localhost:5102/api';

export async function apiGet<T>(path: string): Promise<T> {
    const normalizedPath = path.startsWith('/api/') ? path.slice(4) : path;
    const url = `${API_BASE}${normalizedPath.startsWith('/') ? '' : '/'}${normalizedPath}`;

    const res = await fetch(url, {
        headers: { Accept: 'application/json' }
    });

    if (!res.ok) {
        throw new Error(`API ${res.status}: ${res.statusText} (${url})`);
    }

    return res.json() as Promise<T>;
}

export function mediaUrl(path?: string | null): string {
    if (!path) return '';
    if (/^https?:\/\//i.test(path)) return path;
    return path.startsWith('/') ? path : `/${path}`;
}

// НОВОЕ: скачивание файла по API-пути
export async function downloadFile(
    path: string,
    fallbackFileName: string
): Promise<void> {
    const normalizedPath = path.startsWith('/api/') ? path.slice(4) : path;
    const url = `${API_BASE}${normalizedPath.startsWith('/') ? '' : '/'}${normalizedPath}`;

    const res = await fetch(url);

    if (!res.ok) {
        // Попробуем вытащить сообщение из JSON-ошибки API
        let message = `API ${res.status}: ${res.statusText}`;
        try {
            const data = await res.json();
            if (data?.message) message = data.message;
        } catch {
            /* ignore */
        }
        throw new Error(message);
    }

    // Если сервер вернул JSON вместо файла — это ошибка
    const contentType = res.headers.get('Content-Type') ?? '';
    if (contentType.includes('application/json')) {
        const data = await res.json().catch(() => null);
        throw new Error(data?.message ?? 'Сервер вернул JSON вместо файла');
    }

    const fileName = getFileNameFromDisposition(
        res.headers.get('Content-Disposition'),
        fallbackFileName
    );

    const blob = await res.blob();
    const objectUrl = URL.createObjectURL(blob);

    try {
        const a = document.createElement('a');
        a.href = objectUrl;
        a.download = fileName;
        document.body.appendChild(a);
        a.click();
        a.remove();
    } finally {
        // Даём браузеру время начать скачивание
        setTimeout(() => URL.revokeObjectURL(objectUrl), 1000);
    }
}

function getFileNameFromDisposition(
    header: string | null,
    fallback: string
): string {
    if (!header) return fallback;

    // filename*=UTF-8''имя.pdf
    const utf8 = header.match(/filename\*=(?:UTF-8'')?([^;]+)/i);
    if (utf8) {
        try {
            return decodeURIComponent(utf8[1].trim().replace(/^"|"$/g, ''));
        } catch {
            /* ignore */
        }
    }

    // filename="имя.pdf"
    const simple = header.match(/filename="?([^";]+)"?/i);
    if (simple) return simple[1].trim();

    return fallback;
}

export { API_BASE };