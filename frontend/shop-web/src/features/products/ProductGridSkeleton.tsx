/** Grey shapes where the cards will appear, so the page doesn't jump when the products arrive. */
export function ProductGridSkeleton() {
  return (
    <div role="status">
      <span className="visually-hidden">Loading...</span>
      <div className="product-grid" aria-hidden="true">
        {Array.from({ length: 8 }, (_, index) => (
          <div key={index} className="product-card skeleton" />
        ))}
      </div>
    </div>
  );
}
