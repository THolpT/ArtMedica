import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import '../style/documents_style.css';
import { apiGet, downloadFile } from '../api';

interface ApiDocumentType {
  id: string;
  name: string;
}

interface ApiDocument {
  id: string;
  name: string;
  url: string;
  type: ApiDocumentType;
}

const Documents = () => {
  const [types, setTypes] = useState<ApiDocumentType[]>([]);
  const [documents, setDocuments] = useState<ApiDocument[]>([]);
  const [openSections, setOpenSections] = useState<string[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [downloadingId, setDownloadingId] = useState<string | null>(null);
  const [downloadError, setDownloadError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    Promise.all([
      apiGet<ApiDocumentType[]>('/public/document-types'),
      apiGet<ApiDocument[]>('/public/documents'),
    ])
      .then(([typesData, documentsData]) => {
        if (cancelled) return;

        setTypes(typesData);
        setDocuments(documentsData);

        // По умолчанию открываем первый тип документов, если он есть
        setOpenSections((prev) =>
          prev.length > 0
            ? prev
            : typesData[0]
              ? [typesData[0].id]
              : []
        );
      })
      .catch((e: unknown) => {
        if (cancelled) return;
        setError(
          e instanceof Error ? e.message : 'Не удалось загрузить документы'
        );
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const toggleSection = (id: string) => {
    setOpenSections((prev) =>
      prev.includes(id)
        ? prev.filter((item) => item !== id)
        : [...prev, id]
    );
  };

  const handleDownload = async (doc: ApiDocument) => {
    try {
      setDownloadError(null);
      setDownloadingId(doc.id);
      await downloadFile(`/public/documents/${doc.id}/download`, doc.name);
    } catch (e) {
      setDownloadError(
        e instanceof Error ? e.message : 'Не удалось скачать документ'
      );
    } finally {
      setDownloadingId(null);
    }
  };

  return (
    <main className="documents-page">
      <div className="container">
        <nav className="breadcrumbs">
          <Link to="/">Арт-Медика</Link>
          <span className="separator">&gt;</span>
          <span className="current">Документация</span>
        </nav>

        <header className="page-header">
          <h1 className="page-title">Документация</h1>
        </header>

        {loading && <p>Загрузка…</p>}

        {error && (
          <p className="empty-message">
            Не удалось загрузить документы: {error}
          </p>
        )}

        {!loading && !error && types.length === 0 && (
          <p className="empty-message">Документы отсутствуют</p>
        )}

        {!loading && !error && downloadError && (
          <p className="empty-message">{downloadError}</p>
        )}

        {!loading && !error && types.length > 0 && (
          <div className="accordion-list">
            {types.map((type) => {
              const isOpen = openSections.includes(type.id);
              const typeDocuments = documents.filter(
                (doc) => doc.type.id === type.id
              );

              return (
                <div
                  className={`accordion-item ${isOpen ? 'active' : ''}`}
                  key={type.id}
                >
                  <button
                    className="accordion-header"
                    onClick={() => toggleSection(type.id)}
                    type="button"
                  >
                    <span className="accordion-title">{type.name}</span>
                    <span
                      className={`accordion-icon ${isOpen ? 'open' : ''}`}
                    >
                      {isOpen ? '↑' : '↓'}
                    </span>
                  </button>

                  {isOpen && (
                    <div className="accordion-body">
                      {typeDocuments.length === 0 ? (
                        <p className="empty-message">
                          Документы отсутствуют
                        </p>
                      ) : (
                        <ul className="document-list">
                          {typeDocuments.map((doc) => (
                            <li key={doc.id} className="document-item">
                              <div className="document-info">
                                <svg
                                  className="file-icon"
                                  width="18"
                                  height="22"
                                  viewBox="0 0 18 22"
                                  fill="none"
                                  xmlns="http://www.w3.org/2000/svg"
                                >
                                  <path
                                    d="M11 1H3C2.46957 1 1.96086 1.21071 1.58579 1.58579C1.21071 1.96086 1 2.46957 1 3V19C1 19.5304 1.21071 20.0391 1.58579 20.4142C1.96086 20.7893 2.46957 21 3 21H15C15.5304 21 16.0391 20.7893 16.4142 20.4142C16.7893 20.0391 17 19.5304 17 19V7L11 1Z"
                                    stroke="#1a1a1a"
                                    strokeWidth="1.5"
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                  />
                                  <path
                                    d="M11 1V7H17"
                                    stroke="#1a1a1a"
                                    strokeWidth="1.5"
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                  />
                                  <path
                                    d="M13 12H5"
                                    stroke="#1a1a1a"
                                    strokeWidth="1.5"
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                  />
                                  <path
                                    d="M13 16H5"
                                    stroke="#1a1a1a"
                                    strokeWidth="1.5"
                                    strokeLinecap="round"
                                    strokeLinejoin="round"
                                  />
                                </svg>

                                <span className="document-name">
                                  {doc.name}
                                </span>
                              </div>

                              <button
                                type="button"
                                className="download-btn"
                                onClick={() => handleDownload(doc)}
                                disabled={downloadingId === doc.id}
                                aria-label={`Скачать ${doc.name}`}
                              >
                                {downloadingId === doc.id ? (
                                  <span
                                    className="download-spinner"
                                    aria-hidden="true"
                                  />
                                ) : (
                                  <svg
                                    width="20"
                                    height="20"
                                    viewBox="0 0 24 24"
                                    fill="none"
                                    xmlns="http://www.w3.org/2000/svg"
                                  >
                                    <path
                                      d="M21 15V19C21 19.5304 20.7893 20.0391 20.4142 20.4142C20.0391 20.7893 19.5304 21 19 21H5C4.46957 21 3.96086 20.7893 3.58579 20.4142C3.21071 20.0391 3 19.5304 3 19V15"
                                      stroke="#1a1a1a"
                                      strokeWidth="1.5"
                                      strokeLinecap="round"
                                      strokeLinejoin="round"
                                    />
                                    <path
                                      d="M7 10L12 15L17 10"
                                      stroke="#1a1a1a"
                                      strokeWidth="1.5"
                                      strokeLinecap="round"
                                      strokeLinejoin="round"
                                    />
                                    <path
                                      d="M12 15V3"
                                      stroke="#1a1a1a"
                                      strokeWidth="1.5"
                                      strokeLinecap="round"
                                      strokeLinejoin="round"
                                    />
                                  </svg>
                                )}
                              </button>
                            </li>
                          ))}
                        </ul>
                      )}
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        )}
      </div>
    </main>
  );
};

export default Documents;