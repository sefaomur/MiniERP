type LoadingBlockProps = {
  /** Gösterilecek iskelet satır sayısı. */
  rows?: number;
};

export const LoadingBlock = ({ rows = 4 }: LoadingBlockProps) => (
  <div className="space-y-2.5 py-2" role="status" aria-busy="true">
    <span className="sr-only">Yükleniyor</span>
    {Array.from({ length: rows }).map((_, i) => (
      <div key={i} className={`skeleton h-4 ${i === 0 ? 'w-1/3' : i % 3 === 0 ? 'w-2/3' : 'w-full'}`} />
    ))}
  </div>
);
