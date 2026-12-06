import React from "react";
import ReactDOM from "react-dom/client";
import App from "./App";
import { createBrowserHistory } from "./router/history";
import "./styles.css";

ReactDOM.createRoot(document.getElementById("root")!).render(
  <React.StrictMode>
    <App history={createBrowserHistory()} />
  </React.StrictMode>
);
